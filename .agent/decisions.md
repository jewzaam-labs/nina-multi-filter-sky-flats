- 2026-12-02: installed GNU Make 4.4.1 on the host with `winget install --exact --id ezwinports.make --source winget --scope user` (portable zip from sourceforge.net/projects/ezwinports, SHA256 fb66a02b530f7466f6222ce53c0b602c5288e601547a034e4156a512dd895ee7 verified by winget, binary NotSigned, Defender custom scan clean). Alternatives seen: GnuWin32.Make 3.81 (old), WinLibs (full toolchain, heavy).

- 2026-12-06: added coverlet.msbuild 10.1.1 (test project only) for the 90% Core line-coverage gate (standards: testing). scripts/reachability.py copied from standards.
