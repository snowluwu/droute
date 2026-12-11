#include "pch.h"
#include "src/core/config.hpp"
#include "src/core/inject.hpp"
#include "src/core/logger.hpp"
#include "src/hook/process.hpp"
#include "version.h"
#include <weave.h>

namespace droute {
    static BYTE* g_entry = nullptr;
    static BYTE g_entryBytes[14]{};

    static bool ReplaceEntry(const BYTE* bytes) {
        DWORD protection;
        if (!VirtualProtect(g_entry, sizeof(g_entryBytes), PAGE_EXECUTE_READWRITE, &protection))
            return false;
        memcpy(g_entry, bytes, sizeof(g_entryBytes));
        DWORD ignored;
        const BOOL restored = VirtualProtect(g_entry, sizeof(g_entryBytes), protection, &ignored);
        return FlushInstructionCache(GetCurrentProcess(), g_entry, sizeof(g_entryBytes)) && restored;
    }

    static bool Start() {
        wchar_t path[32768];
        const DWORD length = GetModuleFileNameW(nullptr, path, _countof(path));
        if (!length || length >= _countof(path))
            return false;

        g_ourDir.assign(path, length);
        const auto separator = g_ourDir.find_last_of(L"\\/");
        if (separator == std::wstring::npos)
            return false;
        g_ourDir.resize(separator);

        HMODULE pinned;
        if (!GetModuleHandleExW(GET_MODULE_HANDLE_EX_FLAG_FROM_ADDRESS | GET_MODULE_HANDLE_EX_FLAG_PIN,
                               reinterpret_cast<LPCWSTR>(&Start), &pinned))
            return false;

        wchar_t modulePath[32768];
        const DWORD moduleLength = GetModuleFileNameW(pinned, modulePath, _countof(modulePath));
        if (!moduleLength || moduleLength >= _countof(modulePath))
            return false;
        g_moduleDir.assign(modulePath, moduleLength);
        const auto moduleSeparator = g_moduleDir.find_last_of(L"\\/");
        if (moduleSeparator == std::wstring::npos)
            return false;
        g_moduleDir.resize(moduleSeparator);
        Logger::Init();
        g_cfg.Load();
        const bool injected = IsInjected();
        LOG_INFO("event=session.start droute=" DROUTE_VERSION " weave=%s injected=%s", weave::GetVersion(),
                 injected ? "yes" : "no");

        // The root updater needs the process hook, but does not use the proxy. An injected
        // payload always runs inside a client, and the native client also lives in a
        // directory that is not named app-*, so it must not take this branch.
        const size_t parent = g_ourDir.find_last_of(L"\\/");
        const std::wstring directory = g_ourDir.substr(parent == std::wstring::npos ? 0 : parent + 1);
        const bool appProcess = directory.size() > 4 && _wcsnicmp(directory.c_str(), L"app-", 4) == 0;
        if (!appProcess && !injected) {
            Logger::Ready();
            if (!InstallProcessHook()) {
                LOG_ERROR("failed to install updater process hook");
                return false;
            }
            LOG_INFO("event=droute.ready mode=updater");
            LOG_DEBUG("event=droute.process path=%S", path);
            return true;
        }

        weave::Options options{};
        options.size = sizeof(options);
        options.api_version = WEAVE_API_VERSION;
        options.host = g_cfg.host.c_str();
        options.port = g_cfg.port;
        options.username = g_cfg.user.c_str();
        options.password = g_cfg.password.c_str();
        options.connect_timeout_ms = g_cfg.connectTimeout;
        options.reconnect_interval_ms = g_cfg.reconnectInterval;
        options.log_level = static_cast<uint32_t>(g_cfg.logLevel);
        options.log_callback = Logger::Receive;
        const auto configured = weave::Configure(options);
        if (configured != WEAVE_OK) {
            LOG_ERROR("weave configuration failed: result=%d", configured);
            return false;
        }
        const auto started = weave::Start();
        if (started != WEAVE_OK) {
            LOG_ERROR("weave startup failed: result=%d error=%lu", started, GetLastError());
            return false;
        }
        Logger::Ready();
        if (!InstallProcessHook()) {
            LOG_ERROR("failed to install process hook");
            weave::Stop();
            return false;
        }
        LOG_INFO("event=droute.ready");
        LOG_DEBUG("event=droute.process path=%S", path);
        return true;
    }

    static int WINAPI Enter() {
        // restore the executable before entering its crt, outside the loader lock
        if (!ReplaceEntry(g_entryBytes))
            ExitProcess(ERROR_DLL_INIT_FAILED);
        try {
            if (!Start())
                ExitProcess(ERROR_DLL_INIT_FAILED);
        } catch (...) {
            OutputDebugStringA("droute: startup failed\n");
            ExitProcess(ERROR_DLL_INIT_FAILED);
        }
        return reinterpret_cast<int (WINAPI*)()>(g_entry)();
    }

    static bool ScheduleStart() {
        auto image = reinterpret_cast<BYTE*>(GetModuleHandleW(nullptr));
        auto dos = reinterpret_cast<IMAGE_DOS_HEADER*>(image);
        auto nt = reinterpret_cast<IMAGE_NT_HEADERS64*>(image + dos->e_lfanew);
        const DWORD offset = nt->OptionalHeader.AddressOfEntryPoint;
        if (!offset || offset > nt->OptionalHeader.SizeOfImage - sizeof(g_entryBytes))
            return false;
        g_entry = image + offset;
        memcpy(g_entryBytes, g_entry, sizeof(g_entryBytes));
        BYTE jump[14]{0xFF, 0x25, 0, 0, 0, 0};
        const auto target = reinterpret_cast<uintptr_t>(&Enter);
        memcpy(jump + 6, &target, sizeof(target));
        return ReplaceEntry(jump);
    }

    static DWORD WINAPI StartInjected(void*) {
        bool started = false;
        try {
            started = Start();
        } catch (...) {
            OutputDebugStringA("droute: injected startup failed\n");
        }
        if (!started)
            ExitProcess(ERROR_DLL_INIT_FAILED);
        // the injecting process keeps the target suspended until this point
        NotifyInjectedReady();
        return 0;
    }

    // An injected module owns no entry point to defer into, so the work runs on its own
    // thread while DllMain returns at once and releases the loader lock.
    static bool ScheduleInjectedStart() {
        MarkInjected();
        const HANDLE thread = CreateThread(nullptr, 0, StartInjected, nullptr, 0, nullptr);
        if (!thread)
            return false;
        CloseHandle(thread);
        return true;
    }
}

extern "C" __declspec(dllexport) BOOL APIENTRY DllMain(HMODULE module, DWORD reason, LPVOID reserved) {
    if (reason != DLL_PROCESS_ATTACH)
        return TRUE;
    DisableThreadLibraryCalls(module);
    // reserved is set only for a static import, which is the electron integration path
    return reserved ? (droute::ScheduleStart() ? TRUE : FALSE)
                    : (droute::ScheduleInjectedStart() ? TRUE : FALSE);
}
