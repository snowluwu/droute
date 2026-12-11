#pragma once

#include "pch.h"

namespace droute {

    // The injected library signals this event once initialization finished, so the injecting
    // process can keep the target suspended until the hooks are live.
    std::wstring ReadyEventName(DWORD processId);

    // True when the module was injected with LoadLibraryW instead of imported by the executable.
    bool IsInjected();

    void MarkInjected();

    // Signals the injecting process that initialization finished inside an injected module.
    void NotifyInjectedReady();

    // Injects libraryPath into process and waits for readiness.
    // The caller keeps ownership of the primary thread: resume it after a successful injection.
    bool InjectLibrary(HANDLE process, DWORD processId, const std::wstring& libraryPath, DWORD timeoutMs,
        std::wstring& error);

}
