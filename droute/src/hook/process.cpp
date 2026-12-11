#include "pch.h"
#include "src/hook/process.hpp"
#include "src/core/inject.hpp"
#include "src/core/logger.hpp"

namespace droute {

    std::wstring g_ourDir;
    std::wstring g_moduleDir;

    namespace Hooks {
        decltype(&CreateProcessW) Real_CreateProcessW = nullptr;
        decltype(&CreateProcessW) Real_SystemCreateProcessW = nullptr;
    }

    static bool IsDiscordApp(const std::wstring& name) {
        return _wcsicmp(name.c_str(), L"Discord.exe") == 0 || _wcsicmp(name.c_str(), L"DiscordCanary.exe") == 0 ||
               _wcsicmp(name.c_str(), L"DiscordPTB.exe") == 0;
    }

    // executables of the native client; it ignores the loader search order, so the
    // library has to be injected instead of being placed next to the executable
    static bool IsNativeClientExecutable(const std::wstring& name) {
        return _wcsicmp(name.c_str(), L"Discord.exe") == 0 ||
               _wcsicmp(name.c_str(), L"DiscordDevelopment.exe") == 0 ||
               _wcsicmp(name.c_str(), L"discord_media.exe") == 0;
    }

    // an app-* folder holds the electron client, whose Discord.exe imports version.dll;
    // the native client shares the executable name but has no version folder
    static bool IsVersionFolder(const std::wstring& directory) {
        const size_t separator = directory.find_last_of(L"\\/");
        const std::wstring name = directory.substr(separator == std::wstring::npos ? 0 : separator + 1);
        return name.size() > 4 && _wcsnicmp(name.c_str(), L"app-", 4) == 0;
    }

    bool InstallProcessHook() {
        HMODULE local = GetModuleHandleW(L"kernel32.dll");
        wchar_t path[MAX_PATH];
        UINT length = GetSystemDirectoryW(path, _countof(path));
        if (!local || !length || length >= _countof(path) ||
            wcscat_s(path, L"\\kernel32.dll") != 0)
            return false;
        HMODULE system = LoadLibraryW(path);
        if (!system)
            return false;
        void* localTarget = reinterpret_cast<void*>(GetProcAddress(local, "CreateProcessW"));
        void* systemTarget = reinterpret_cast<void*>(GetProcAddress(system, "CreateProcessW"));
        if (!localTarget || !systemTarget) {
            FreeLibrary(system);
            return false;
        }
        if (MH_Initialize() != MH_OK) {
            FreeLibrary(system);
            return false;
        }
        if (MH_CreateHook(localTarget, Mine_CreateProcessW,
                          reinterpret_cast<void**>(&Hooks::Real_CreateProcessW)) != MH_OK ||
            (systemTarget != localTarget &&
             MH_CreateHook(systemTarget, Mine_SystemCreateProcessW,
                           reinterpret_cast<void**>(&Hooks::Real_SystemCreateProcessW)) != MH_OK) ||
            MH_EnableHook(MH_ALL_HOOKS) != MH_OK) {
            MH_Uninitialize();
            FreeLibrary(system);
            return false;
        }
        // Keep the module loaded for as long as its detour is active.
        return true;
    }

    static bool DeployDlls(const std::wstring& targetDir) {
        static std::mutex mutex;
        std::lock_guard<std::mutex> lock(mutex);
        const wchar_t* names[] = {L"weave_proxy.dll", L"droute.dll", L"version.dll"};
        std::wstring sources[3], targets[3], staged[3], backups[3];
        bool exists[3]{}, published[3]{};
        const std::wstring suffix = L".droute." + std::to_wstring(GetCurrentProcessId()) + L".tmp";
        bool complete = true;
        for (size_t i = 0; i < 3; ++i) {
            sources[i] = g_moduleDir + L"\\" + names[i];
            targets[i] = targetDir + L"\\" + names[i];
            exists[i] = GetFileAttributesW(targets[i].c_str()) != INVALID_FILE_ATTRIBUTES;
            complete = complete && exists[i];
            staged[i] = targets[i] + suffix;
            backups[i] = staged[i] + L".bak";
        }
        if (complete)
            return true;
        DWORD error = ERROR_SUCCESS;
        for (size_t i = 0; i < 3; ++i) {
            if (!CopyFileW(sources[i].c_str(), staged[i].c_str(), FALSE) ||
                (exists[i] && !CopyFileW(targets[i].c_str(), backups[i].c_str(), FALSE))) {
                error = GetLastError();
                break;
            }
        }
        for (size_t i = 0; !error && i < 3; ++i) {
            if (!MoveFileExW(staged[i].c_str(), targets[i].c_str(), MOVEFILE_REPLACE_EXISTING | MOVEFILE_WRITE_THROUGH))
                error = GetLastError();
            else
                published[i] = true;
        }
        if (error) {
            for (int i = 2; i >= 0; --i) {
                if (!published[i])
                    continue;
                const BOOL restored = exists[i]
                    ? MoveFileExW(backups[i].c_str(), targets[i].c_str(), MOVEFILE_REPLACE_EXISTING | MOVEFILE_WRITE_THROUGH)
                    : DeleteFileW(targets[i].c_str());
                if (!restored)
                    LOG_ERROR("rollback failed path=%S backup=%S error=%lu", targets[i].c_str(), backups[i].c_str(), GetLastError());
            }
            LOG_ERROR("patch deployment failed target=%S error=%lu", targetDir.c_str(), error);
        } else {
            LOG_DEBUG("deployed patch to %S", targetDir.c_str());
        }
        for (size_t i = 0; i < 3; ++i) {
            DeleteFileW(staged[i].c_str());
            // keep backups when rollback failed
            if (!error || !published[i])
                DeleteFileW(backups[i].c_str());
        }
        SetLastError(error);
        return error == ERROR_SUCCESS;
    }

    // the native client cannot be reached through the loader, so the child starts
    // suspended, receives the library, and runs only once the hooks are live
    static BOOL SpawnInjected(decltype(&CreateProcessW) real, LPCWSTR lpApplicationName, LPWSTR lpCommandLine,
        LPSECURITY_ATTRIBUTES lpProcessAttributes, LPSECURITY_ATTRIBUTES lpThreadAttributes,
        BOOL bInheritHandles, DWORD dwCreationFlags, LPVOID lpEnvironment, LPCWSTR lpCurrentDirectory,
        LPSTARTUPINFOW lpStartupInfo, LPPROCESS_INFORMATION lpProcessInformation, const std::wstring& executable)
    {
        const std::wstring library = g_moduleDir + L"\\droute.dll";
        const DWORD flags = dwCreationFlags | CREATE_SUSPENDED;

        if (!real(lpApplicationName, lpCommandLine, lpProcessAttributes, lpThreadAttributes,
                  bInheritHandles, flags, lpEnvironment, lpCurrentDirectory, lpStartupInfo,
                  lpProcessInformation))
            return FALSE;

        std::wstring error;
        const bool injected = InjectLibrary(lpProcessInformation->hProcess, lpProcessInformation->dwProcessId,
                                            library, 15000, error);
        if (!injected) {
            LOG_ERROR("event=native.inject.failed executable=%S pid=%lu error=%s", executable.c_str(),
                      lpProcessInformation->dwProcessId, error.c_str());
            TerminateProcess(lpProcessInformation->hProcess, ERROR_DLL_INIT_FAILED);
            CloseHandle(lpProcessInformation->hThread);
            CloseHandle(lpProcessInformation->hProcess);
            SetLastError(ERROR_DLL_INIT_FAILED);
            return FALSE;
        }

        if (!(dwCreationFlags & CREATE_SUSPENDED) && ResumeThread(lpProcessInformation->hThread) == static_cast<DWORD>(-1)) {
            const DWORD resumeError = GetLastError();
            LOG_ERROR("event=native.resume.failed executable=%S pid=%lu error=%lu", executable.c_str(),
                      lpProcessInformation->dwProcessId, resumeError);
            TerminateProcess(lpProcessInformation->hProcess, ERROR_DLL_INIT_FAILED);
            CloseHandle(lpProcessInformation->hThread);
            CloseHandle(lpProcessInformation->hProcess);
            SetLastError(resumeError);
            return FALSE;
        }

        LOG_INFO("event=native.inject.ready executable=%S pid=%lu", executable.c_str(), lpProcessInformation->dwProcessId);
        return TRUE;
    }

}

static BOOL CreateProcessWithPatch(decltype(&CreateProcessW) real, LPCWSTR lpApplicationName, LPWSTR lpCommandLine,
    LPSECURITY_ATTRIBUTES lpProcessAttributes, LPSECURITY_ATTRIBUTES lpThreadAttributes,
    BOOL bInheritHandles, DWORD dwCreationFlags, LPVOID lpEnvironment, LPCWSTR lpCurrentDirectory,
    LPSTARTUPINFOW lpStartupInfo, LPPROCESS_INFORMATION lpProcessInformation)
{
    const DWORD incomingError = GetLastError();
    // deploy before the new process loads version.dll
    std::wstring exePath;

    if (lpApplicationName && lpApplicationName[0]) {
        exePath = lpApplicationName;
    } else if (lpCommandLine && lpCommandLine[0]) {
        LPWSTR p = lpCommandLine;
        if (*p == L'"') {
            ++p;
            while (*p && *p != L'"')
                exePath += *p++;
        } else {
            while (*p && *p != L' ')
                exePath += *p++;
        }
    }

    if (!exePath.empty()) {
        if (exePath.find_first_of(L"\\/") == std::wstring::npos) {
            std::wstring dir;
            if (lpCurrentDirectory && lpCurrentDirectory[0]) {
                dir = lpCurrentDirectory;
            } else {
                const DWORD capacity = GetCurrentDirectoryW(0, nullptr);
                if (capacity) {
                    dir.resize(capacity);
                    const DWORD length = GetCurrentDirectoryW(capacity, &dir[0]);
                    if (length > 0 && length < capacity)
                        dir.resize(length);
                    else
                        dir.clear();
                }
            }
            if (!dir.empty())
                exePath = dir + L"\\" + exePath;
        }

        size_t sep = exePath.find_last_of(L"\\/");
        if (sep != std::wstring::npos) {
            std::wstring fileName = exePath.substr(sep + 1);
            std::wstring targetDir = exePath.substr(0, sep);

            if (droute::IsDiscordApp(fileName) && _wcsicmp(targetDir.c_str(), droute::g_ourDir.c_str()) != 0) {

                LOG_DEBUG("discord launch detected: %S", exePath.c_str());

                const size_t appSeparator = targetDir.find_last_of(L"\\/");
                if (appSeparator != std::wstring::npos) {
                    const std::wstring appName = targetDir.substr(appSeparator + 1);
                    if (appName.compare(0, 4, L"app-") == 0 && appName.size() > 4) {
                        if (!droute::DeployDlls(targetDir))
                            LOG_ERROR("continuing discord launch after patch deployment failure: %S", targetDir.c_str());
                    }
                }
            }

            // the native client ships as a flat directory and never imports version.dll
            if (droute::IsNativeClientExecutable(fileName) && !droute::IsVersionFolder(targetDir) &&
                _wcsicmp(targetDir.c_str(), droute::g_moduleDir.c_str()) != 0)
                return droute::SpawnInjected(real, lpApplicationName, lpCommandLine, lpProcessAttributes,
                                              lpThreadAttributes, bInheritHandles, dwCreationFlags, lpEnvironment,
                                              lpCurrentDirectory, lpStartupInfo, lpProcessInformation, exePath);
        }
    }

    SetLastError(incomingError);
    return real(lpApplicationName, lpCommandLine, lpProcessAttributes,
        lpThreadAttributes, bInheritHandles, dwCreationFlags, lpEnvironment,
        lpCurrentDirectory, lpStartupInfo, lpProcessInformation);
}

BOOL WINAPI Mine_CreateProcessW(LPCWSTR app, LPWSTR cmd, LPSECURITY_ATTRIBUTES process, LPSECURITY_ATTRIBUTES thread,
    BOOL inherit, DWORD flags, LPVOID env, LPCWSTR dir, LPSTARTUPINFOW startup, LPPROCESS_INFORMATION info) {
    return CreateProcessWithPatch(droute::Hooks::Real_CreateProcessW, app, cmd, process, thread, inherit, flags, env, dir, startup, info);
}

BOOL WINAPI Mine_SystemCreateProcessW(LPCWSTR app, LPWSTR cmd, LPSECURITY_ATTRIBUTES process, LPSECURITY_ATTRIBUTES thread,
    BOOL inherit, DWORD flags, LPVOID env, LPCWSTR dir, LPSTARTUPINFOW startup, LPPROCESS_INFORMATION info) {
    return CreateProcessWithPatch(droute::Hooks::Real_SystemCreateProcessW, app, cmd, process, thread, inherit, flags, env, dir, startup, info);
}
