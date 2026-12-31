using System;
using System.Runtime.InteropServices;

namespace HyperText.Painting.Images.Avif;

// The native library "dav1d", which decodes the pictures in AVIF files. It is not a part of any
// package that we use. An application can deliver it, and many Linux systems contain it. Only this
// format needs it.
internal sealed unsafe class Dav1dLibrary
{
    // The structures have a fixed layout for all versions with this number.
    private const uint SupportedVersion = 7;
    private const int VersionShift = 16;

    // The first file is one beside the application, and the others are those of the system.
    private static readonly string[] Names =
    [
        "dav1d",
        "libdav1d.so.7",
        "libdav1d.7.dylib",
        "libdav1d-7",
    ];

    private static readonly Lazy<Dav1dLibrary?> LoadedLibrary = new(Load);

    private readonly delegate* unmanaged[Cdecl]<Dav1dSettings*, void> _fillSettings;
    private readonly delegate* unmanaged[Cdecl]<nint*, Dav1dSettings*, int> _open;
    private readonly delegate* unmanaged[Cdecl]<nint*, void> _close;
    private readonly delegate* unmanaged[Cdecl]<nint, void> _flush;
    private readonly delegate* unmanaged[Cdecl]<Dav1dData*, nuint, byte*> _createData;
    private readonly delegate* unmanaged[Cdecl]<Dav1dData*, void> _releaseData;
    private readonly delegate* unmanaged[Cdecl]<nint, Dav1dData*, int> _sendData;
    private readonly delegate* unmanaged[Cdecl]<nint, Dav1dPicture*, int> _receivePicture;
    private readonly delegate* unmanaged[Cdecl]<Dav1dPicture*, void> _releasePicture;

    // Null if the library is missing or too old
    public static Dav1dLibrary? Current => LoadedLibrary.Value;

    private Dav1dLibrary(nint library)
    {
        _fillSettings = (delegate* unmanaged[Cdecl]<Dav1dSettings*, void>)NativeLibrary.GetExport(library, "dav1d_default_settings");
        _open = (delegate* unmanaged[Cdecl]<nint*, Dav1dSettings*, int>)NativeLibrary.GetExport(library, "dav1d_open");
        _close = (delegate* unmanaged[Cdecl]<nint*, void>)NativeLibrary.GetExport(library, "dav1d_close");
        _flush = (delegate* unmanaged[Cdecl]<nint, void>)NativeLibrary.GetExport(library, "dav1d_flush");
        _createData = (delegate* unmanaged[Cdecl]<Dav1dData*, nuint, byte*>)NativeLibrary.GetExport(library, "dav1d_data_create");
        _releaseData = (delegate* unmanaged[Cdecl]<Dav1dData*, void>)NativeLibrary.GetExport(library, "dav1d_data_unref");
        _sendData = (delegate* unmanaged[Cdecl]<nint, Dav1dData*, int>)NativeLibrary.GetExport(library, "dav1d_send_data");
        _receivePicture = (delegate* unmanaged[Cdecl]<nint, Dav1dPicture*, int>)NativeLibrary.GetExport(library, "dav1d_get_picture");
        _releasePicture = (delegate* unmanaged[Cdecl]<Dav1dPicture*, void>)NativeLibrary.GetExport(library, "dav1d_picture_unref");
    }

    public Dav1dSettings CreateSettings()
    {
        Dav1dSettings settings;
        _fillSettings(&settings);
        return settings;
    }

    // The result is 0 if this is not possible.
    public nint Open(Dav1dSettings settings)
    {
        nint decoder = 0;
        return _open(&decoder, &settings) == 0
            ? decoder
            : 0;
    }

    public void Close(nint decoder)
    {
        _close(&decoder);
    }

    // Removes all earlier pictures from the memory of the decoder.
    public void Flush(nint decoder)
    {
        _flush(decoder);
    }

    // Returns the memory for the data. It is empty if there is not enough memory.
    public Span<byte> CreateData(Dav1dData* data, int length)
    {
        var memory = _createData(data, (nuint)length);
        return memory is null
            ? []
            : new Span<byte>(memory, length);
    }

    public void ReleaseData(Dav1dData* data)
    {
        _releaseData(data);
    }

    // The decoder uses some or all of the data.
    public int SendData(nint decoder, Dav1dData* data)
    {
        return _sendData(decoder, data);
    }

    public int ReceivePicture(nint decoder, Dav1dPicture* picture)
    {
        return _receivePicture(decoder, picture);
    }

    public void ReleasePicture(Dav1dPicture* picture)
    {
        _releasePicture(picture);
    }

    private static Dav1dLibrary? Load()
    {
        // Windows would otherwise also look in the current directory, where somebody could put
        // another library with this name.
        const DllImportSearchPath Places = DllImportSearchPath.AssemblyDirectory | DllImportSearchPath.System32;
        foreach (var name in Names)
        {
            if (!NativeLibrary.TryLoad(name, typeof(Dav1dLibrary).Assembly, Places, out var library))
            {
                continue;
            }

            if (NativeLibrary.TryGetExport(library, "dav1d_version_api", out var function)
                && ((delegate* unmanaged[Cdecl]<uint>)function)() >> VersionShift == SupportedVersion)
            {
                return new Dav1dLibrary(library);
            }

            NativeLibrary.Free(library);
        }

        return null;
    }
}
