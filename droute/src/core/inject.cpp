#include "pch.h"
#include "src/core/inject.hpp"
#include "src/core/logger.hpp"

namespace droute {

    namespace {

        std::atomic<bool> g_injected{ false };

        // kernel32.dll is mapped at the same address in every process of the same
        // architecture, so a local address of its export is valid in the target
        LPTHREAD_START_ROUTINE Kernel32Entry(const char* name) {
            const HMODULE kernel32 = GetModuleHandleW(L"kernel32.dll");
            if (!kernel32)
                return nullptr;
            return reinterpret_cast<LPTHREAD_START_ROUTINE>(GetProcAddress(kernel32, name));
        }

        enum class Machine { Unknown, X86, X64 };

        Machine ProcessMachine(HANDLE process) {
            using IsWow64Process2Fn = BOOL(WINAPI*)(HANDLE, USHORT*, USHORT*);
            static const auto isWow64Process2 = reinterpret_cast<IsWow64Process2Fn>(
                GetProcAddress(GetModuleHandleW(L"kernel32.dll"), "IsWow64Process2"));

            if (isWow64Process2) {
                USHORT processMachine = 0, nativeMachine = 0;
                if (isWow64Process2(process, &processMachine, &nativeMachine)) {
                    const USHORT machine = processMachine == IMAGE_FILE_MACHINE_UNKNOWN
                        ? nativeMachine : processMachine;
                    if (machine == IMAGE_FILE_MACHINE_AMD64)
                        return Machine::X64;
                    if (machine == IMAGE_FILE_MACHINE_I386)
                        return Machine::X86;
                }
                return Machine::Unknown;
            }

            BOOL wow64 = FALSE;
            if (!IsWow64Process(process, &wow64))
                return Machine::Unknown;
#if defined(_WIN64)
            return wow64 ? Machine::X86 : Machine::X64;
#else
            return wow64 ? Machine::Unknown : Machine::X86;
#endif
        }

        Machine HostMachine() {
#if defined(_WIN64)
            return Machine::X64;
#else
            return Machine::X86;
#endif
        }

        // Runs a kernel32 export that takes a single pointer argument inside the target.
        bool RunRemote(HANDLE process, LPTHREAD_START_ROUTINE start, const wchar_t* argument,
                       DWORD timeoutMs, DWORD_PTR& result, std::wstring& error) {
            result = 0;
            const size_t bytes = argument ? (wcslen(argument) + 1) * sizeof(wchar_t) : 0;
            void* remote = nullptr;
            if (bytes) {
                remote = VirtualAllocEx(process, nullptr, bytes, MEM_COMMIT | MEM_RESERVE, PAGE_READWRITE);
                if (!remote) {
                    error = L"VirtualAllocEx failed";
                    return false;
                }
                if (!WriteProcessMemory(process, remote, argument, bytes, nullptr)) {
                    error = L"WriteProcessMemory failed";
                    VirtualFreeEx(process, remote, 0, MEM_RELEASE);
                    return false;
                }
            }

            const HANDLE thread = CreateRemoteThread(process, nullptr, 0, start, remote, 0, nullptr);
            if (!thread) {
                error = L"CreateRemoteThread failed";
                if (remote)
                    VirtualFreeEx(process, remote, 0, MEM_RELEASE);
                return false;
            }

            bool ok = false;
            if (WaitForSingleObject(thread, timeoutMs) != WAIT_OBJECT_0) {
                error = L"remote call did not complete";
            } else {
                DWORD_PTR exitCode = 0;
                if (GetExitCodeThread(thread, reinterpret_cast<LPDWORD>(&exitCode))) {
                    result = exitCode;
                    ok = true;
                } else {
                    error = L"GetExitCodeThread failed";
                }
            }

            CloseHandle(thread);
            if (remote)
                VirtualFreeEx(process, remote, 0, MEM_RELEASE);
            return ok;
        }

    }

    void MarkInjected() {
        g_injected.store(true);
    }

    bool IsInjected() {
        return g_injected.load();
    }

    std::wstring ReadyEventName(DWORD processId) {
        wchar_t name[64];
        swprintf_s(name, L"Local\\droute.ready.%lu", processId);
        return name;
    }

    void NotifyInjectedReady() {
        const std::wstring name = ReadyEventName(GetCurrentProcessId());
        // the injecting process owns the object; a missing event means nobody is waiting
        const HANDLE ready = OpenEventW(EVENT_MODIFY_STATE, FALSE, name.c_str());
        if (!ready) {
            LOG_ERROR("event=inject.ready.failed process=%lu error=%lu", GetCurrentProcessId(), GetLastError());
            return;
        }
        SetEvent(ready);
        CloseHandle(ready);
        LOG_INFO("event=inject.ready process=%lu", GetCurrentProcessId());
    }

    bool InjectLibrary(HANDLE process, DWORD processId, const std::wstring& libraryPath, DWORD timeoutMs,
                       std::wstring& error) {
        error.clear();

        const Machine host = HostMachine();
        const Machine target = ProcessMachine(process);
        if (host == Machine::Unknown || target == Machine::Unknown || host != target) {
            error = L"target process architecture is not compatible with the injected library";
            return false;
        }

        const LPTHREAD_START_ROUTINE loadLibrary = Kernel32Entry("LoadLibraryW");
        const LPTHREAD_START_ROUTINE setDllDirectory = Kernel32Entry("SetDllDirectoryW");
        if (!loadLibrary) {
            error = L"LoadLibraryW is unavailable";
            return false;
        }

        // the dependencies of the injected module are resolved through the process search
        // path, which does not contain the module directory by default
        const size_t separator = libraryPath.find_last_of(L"\\/");
        const std::wstring directory = separator == std::wstring::npos ? std::wstring() : libraryPath.substr(0, separator);
        DWORD_PTR ignored = 0;
        if (!directory.empty() && setDllDirectory && !RunRemote(process, setDllDirectory, directory.c_str(), timeoutMs, ignored, error))
            return false;

        const HANDLE ready = CreateEventW(nullptr, TRUE, FALSE, ReadyEventName(processId).c_str());
        if (!ready) {
            error = L"CreateEventW failed";
            return false;
        }

        DWORD_PTR module = 0;
        const bool loaded = RunRemote(process, loadLibrary, libraryPath.c_str(), timeoutMs, module, error) && module != 0;
        if (!loaded && error.empty())
            error = L"LoadLibraryW failed in the target process";

        bool ok = false;
        if (loaded) {
            const DWORD wait = WaitForSingleObject(ready, timeoutMs);
            ok = wait == WAIT_OBJECT_0;
            if (!ok)
                error = wait == WAIT_TIMEOUT ? L"initialization timeout" : L"initialization did not report readiness";
        }

        CloseHandle(ready);

        if (!directory.empty() && setDllDirectory) {
            // a failed restore must not overwrite the result reported below
            std::wstring ignoredError;
            DWORD_PTR reset = 0;
            RunRemote(process, setDllDirectory, nullptr, timeoutMs, reset, ignoredError);
        }

        LOG_DEBUG("event=inject.result process=%lu library=%S module=0x%llX ready=%s error=%s",
                  processId, libraryPath.c_str(), static_cast<uint64_t>(module), ok ? "yes" : "no", error.c_str());
        return ok;
    }

}
