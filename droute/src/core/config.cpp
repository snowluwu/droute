#include "pch.h"
#include "src/core/config.hpp"

namespace droute {

    Config g_cfg;

    bool Config::Load() {
        HKEY hKey = nullptr;
        LONG res = RegOpenKeyExA(HKEY_CURRENT_USER, "Software\\droute", 0, KEY_READ, &hKey);
        const bool hasRegistryConfig = res == ERROR_SUCCESS;

        if (!hasRegistryConfig)
            LOG_WARN("registry key not found (error=%ld), using defaults", res);

        HKEY proxy = nullptr;
        if (hasRegistryConfig)
            RegOpenKeyExA(hKey, "proxy", 0, KEY_QUERY_VALUE, &proxy);

        auto ReadString = [&](const char* name, std::string& out) {
            DWORD size = 0;
            if (!proxy || RegGetValueA(proxy, nullptr, name, RRF_RT_REG_SZ, nullptr, nullptr, &size) != ERROR_SUCCESS)
                return;

            std::vector<char> buf(size + 1, '\0');
            if (RegGetValueA(proxy, nullptr, name, RRF_RT_REG_SZ, nullptr, buf.data(), &size) == ERROR_SUCCESS)
                out.assign(buf.data());
        };

        auto ReadDword = [](HKEY key, const char* name, uint32_t& out) {
            DWORD size = sizeof(out);
            return key && RegGetValueA(key, nullptr, name, RRF_RT_REG_DWORD, nullptr, &out, &size) == ERROR_SUCCESS;
        };

        ReadString("Host", host);
        if (host.empty()) {
            host = "127.0.0.1";
            LOG_WARN("proxy host is empty, using default %s", host.c_str());
        }

        uint32_t portTmp = port;
        if (ReadDword(proxy, "Port", portTmp)) {
            if (portTmp > 0 && portTmp <= UINT16_MAX) {
                port = static_cast<uint16_t>(portTmp);
            } else {
                LOG_WARN("invalid proxy port %u, using default %u", portTmp, port);
            }
        }

        ReadString("User", user);
        ReadString("Password", password);

        uint32_t tmp;
        if (ReadDword(proxy, "ConnectTimeout", tmp)) {
            if (tmp >= 100 && tmp <= INT_MAX)
                connectTimeout = tmp;
            else
                LOG_WARN("invalid ConnectTimeout=%u, using default %u", tmp, connectTimeout);
        }
        if (ReadDword(proxy, "ReconnectInterval", tmp)) {
            if (tmp >= 100 && tmp <= INT_MAX)
                reconnectInterval = tmp;
            else
                LOG_WARN("invalid ReconnectInterval=%u, using default %u", tmp, reconnectInterval);
        }
        if (ReadDword(hKey, "LogLevel", tmp)) {
            if (tmp <= static_cast<uint32_t>(LogLevel::Error)) {
                logLevel = static_cast<LogLevel>(tmp);
            } else {
                LOG_WARN("invalid LogLevel=%u, using default %s", tmp, LevelToString(logLevel));
            }
        }

        if (proxy)
            RegCloseKey(proxy);
        if (hKey)
            RegCloseKey(hKey);

        const char* authState = "set";
        if (user.empty() && password.empty()) {
            authState = "none";
        } else if (user.empty() || password.empty()) {
            authState = "incomplete";
            LOG_WARN("proxy credentials are incomplete; authentication is disabled");
            user.clear();
            password.clear();
        }

        Logger::SetLevel(logLevel);
        LOG_INFO("event=config.loaded source=%s proxy=%s:%u auth=%s connect_timeout_ms=%u reconnect_interval_ms=%u log_level=%s",
                 hasRegistryConfig ? "registry" : "defaults", host.c_str(), port, authState, connectTimeout,
                 reconnectInterval, LevelToString(logLevel));

        return hasRegistryConfig;
    }

}
