# The native library dav1d

`dav1d` decodes the pictures in AVIF files. The directories contain our own builds for Windows and macOS. On Linux, the library is a package of the system: `libdav1d7` in Debian and Ubuntu, `libdav1d` in Fedora.

## Use in an application

The project file of the application imports `Dav1d.targets`. The build and `dotnet publish` then copy the file for the right system beside the application:

```xml
<Import Project="path/to/Painting/Native/Dav1d.targets" />
```

If the library is missing, AVIF pictures count as damaged. Everything else works.

## How the files were built

1. The source is the unchanged one of Chromium 159: version 1.5.4 of `dav1d` in `third_party/dav1d/libdav1d`.
2. The compiler is clang 23.1.3 on Linux, with `lld` as the linker and NASM for the parts in assembler.
3. The options of Meson are `--buildtype release -Ddefault_library=shared -Denable_tools=false -Denable_tests=false -Dlogging=false`.
4. The targets are `x86_64-w64-windows-gnu`, `aarch64-w64-windows-gnu`, `x86_64-apple-macos12` and `arm64-apple-macos12`.
5. The headers for Windows are those of mingw-w64, and the ones for macOS are Apple's open source headers. Both are in `lib/libc` of the package of Zig 0.14.1.
6. The files for Windows only need `ucrtbase.dll` and `kernel32.dll`. Import libraries for both come from the lists in `lib/libc/mingw/lib-common`, with `llvm-dlltool`. The entry point is a function `DllMainCRTStartup` that only returns 1, because the library does not need the start code of a C runtime. The check of the stack, `chkstk.S`, is from Chromium's copy of compiler-rt.
7. The files for macOS only need `libSystem.B.dylib`, version 12 or newer. The linker has signed the one for Apple processors.
