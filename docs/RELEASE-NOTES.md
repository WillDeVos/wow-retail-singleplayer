## December 6, 2026 — R193 draft: repair inherited compact WPF and cross-platform QA

The newest RP6 readability source exposed three inherited native layout probes that still assumed every page remained directly attached to a `Grid`. They now recognize the existing hidden, touch-pannable compact page viewport and continue checking that its vertical scrollbar stays hidden and horizontal scrolling remains disabled. The missing-client recovery probe also locates the original recovery panel in the actual left column and scales its saved-copy list to the effective viewport height. Failed synthetic probe setup writes a small diagnostic receipt without including launcher settings.

The database-only configuration test now renders its synthetic Unix socket as a POSIX path even when Python runs under Windows path semantics. The regression test asserts forward-slash socket syntax. These changes do not access a database or server.

This is draft source. Exact-head hosted Windows and C++/documentation validation is pending; no physical RP6, installed launcher, client, provider host, server, DELL, or production acceptance is claimed.

## December 6, 2026 — R193 draft: repair inherited compact WPF and cross-platform QA

The newest RP6 readability source exposed three inherited native layout probes that still assumed every page remained directly attached to a `Grid`. They now recognize the existing hidden, touch-pannable compact page viewport and continue checking that its vertical scrollbar stays hidden and horizontal scrolling remains disabled. The missing-client recovery probe also locates the original recovery panel in the actual left column and scales its saved-copy list to the effective viewport height. Failed synthetic probe setup writes a small diagnostic receipt without including launcher settings.

The database-only configuration test now renders its synthetic Unix socket as a POSIX path even when Python runs under Windows path semantics. The regression test asserts forward-slash socket syntax. These changes do not access a database or server.

This is draft source. Exact-head hosted Windows and C++/documentation validation is pending; no physical RP6, installed launcher, client, provider host, server, DELL, or production acceptance is claimed.

undefined