// Lecture video avec Media Foundation, fourni avec Windows
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace MonHorloge
{
    static class Mf
    {
        [DllImport("mfplat.dll", ExactSpelling = true, PreserveSig = false)] static extern void MFStartup(int v, int f);
        [DllImport("mfplat.dll", ExactSpelling = true, PreserveSig = false)] static extern void MFCreateAttributes(out IAttr a, int n);
        [DllImport("mfplat.dll", ExactSpelling = true, PreserveSig = false)] static extern void MFCreateMediaType(out IType t);
        [DllImport("mfreadwrite.dll", ExactSpelling = true, PreserveSig = false)] static extern void MFCreateSourceReaderFromURL([MarshalAs(UnmanagedType.LPWStr)] string u, IAttr a, out IReader r);

        [StructLayout(LayoutKind.Explicit, Size = 24)] struct Var { [FieldOffset(0)] public short vt; [FieldOffset(8)] public long l; }

        [ComImport, Guid("2cd2d921-c447-44a7-a13c-4adabfc247e3"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IAttr { void a1(); void a2(); void a3(); void a4(); [PreserveSig] int GetUINT32(ref Guid k, out int v); [PreserveSig] int GetUINT64(ref Guid k, out long v); void a7(); void a8(); void a9(); void a10(); void a11(); void a12(); void a13(); void a14(); void a15(); void a16(); void a17(); void a18(); void SetUINT32(ref Guid k, int v); }
        [ComImport, Guid("44ae0fa8-ea31-4109-8d2e-4cae4997c555"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IType { void a1(); void a2(); void a3(); void a4(); [PreserveSig] int GetUINT32(ref Guid k, out int v); [PreserveSig] int GetUINT64(ref Guid k, out long v); void a7(); void a8(); void a9(); void a10(); void a11(); void a12(); [PreserveSig] int GetBlob(ref Guid k, [Out, MarshalAs(UnmanagedType.LPArray, SizeParamIndex = 2)] byte[] b, int n, out int len); void a14(); void a15(); void a16(); void a17(); void a18(); void a19(); void a20(); void a21(); void SetGUID(ref Guid k, ref Guid v); }
        [ComImport, Guid("c40a00f2-b93a-4d80-ae8c-5a1c634f58e4"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface ISample { void a1(); void a2(); void a3(); void a4(); void a5(); void a6(); void a7(); void a8(); void a9(); void a10(); void a11(); void a12(); void a13(); void a14(); void a15(); void a16(); void a17(); void a18(); void a19(); void a20(); void a21(); void a22(); void a23(); void a24(); void a25(); void a26(); void a27(); void a28(); void a29(); void a30(); void b1(); void b2(); void b3(); void b4(); void b5(); void b6(); void b7(); void b8(); void ConvertToContiguousBuffer(out IBuf b); }
        [ComImport, Guid("045FA593-8799-42b8-BC8D-8968C6453507"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IBuf { void Lock(out IntPtr p, out int max, out int len); void Unlock(); }
        [ComImport, Guid("70ae66f2-c809-4e4f-8915-bdcb406b7993"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IReader
        {
            void a1(); void SetStreamSelection(int s, [MarshalAs(UnmanagedType.Bool)] bool on); void GetNativeMediaType(int s, int i, out IType t); void GetCurrentMediaType(int s, out IType t); void SetCurrentMediaType(int s, IntPtr r, IType t);
            void SetCurrentPosition(ref Guid f, ref Var v); void ReadSample(int s, int f, out int idx, out int flags, out long time, out ISample smp); void a8(); void a9(); void GetPresentationAttribute(int s, ref Guid k, out Var v);
        }
        static Guid Aperture = new Guid("d7388766-18fe-48c6-a177-ee894867c8c4"), Major = new Guid("48eba18e-f8c9-4687-bf11-0a74c9f96a8f"), Sub = new Guid("f7e34c9a-42e8-4714-b74b-cb29d72c35e5"), Video = new Guid("73646976-0000-0010-8000-00AA00389B71"), Rgb32 = new Guid("00000016-0000-0010-8000-00AA00389B71"), Size = new Guid("1652c33d-d6b2-4012-b834-72030849a37d"), Stride = new Guid("644b4e48-1e02-4516-b0eb-c01ca9d49ac6"), Rotation = new Guid("c380465d-2271-428c-9b83-ecea3b4a85c1"), Process = new Guid("fb394f3d-ccf1-42ee-bbb3-f9b845d5681d"), Duration = new Guid("6c990d33-bb8e-477a-8598-0d5d96fcd88a");
        const int First = unchecked((int)0xFFFFFFFC), Source = unchecked((int)0xFFFFFFFF), All = unchecked((int)0xFFFFFFFE);

        static IReader Open(string path, out int rot)
        {
            MFStartup(0x20070, 0); IAttr a; MFCreateAttributes(out a, 1); a.SetUINT32(ref Process, 1); IReader r; MFCreateSourceReaderFromURL(path, a, out r); Marshal.ReleaseComObject(a);
            r.SetStreamSelection(All, false); r.SetStreamSelection(First, true); IType n; r.GetNativeMediaType(First, 0, out n); if (n.GetUINT32(ref Rotation, out rot) != 0) rot = 0; Marshal.ReleaseComObject(n);
            IType t; MFCreateMediaType(out t); t.SetGUID(ref Major, ref Video); t.SetGUID(ref Sub, ref Rgb32); r.SetCurrentMediaType(First, IntPtr.Zero, t); Marshal.ReleaseComObject(t); return r;
        }
        public static double Seconds(string path)
        {
            int rot; var r = Open(path, out rot); try { Var v; r.GetPresentationAttribute(Source, ref Duration, out v); return v.l / 1e7; } finally { Marshal.ReleaseComObject(r); }
        }
        // Une image par instant demande (secondes croissantes), hauteur reduite a environ 216 pixels
        public static Frames Read(string path, List<double> times, Func<bool> stop)
        {
            int rot, w = 0, h = 0, stride = 0; int[] area = null; var r = Open(path, out rot); var o = new Frames(); byte[] raw = null; int[] last = null;
            try
            {
                Action format = () => { IType t; r.GetCurrentMediaType(First, out t); long s; t.GetUINT64(ref Size, out s); w = (int)(s >> 32); h = (int)s; if (t.GetUINT32(ref Stride, out stride) != 0 || stride == 0) stride = w * 4; var ap = new byte[16]; int al; area = new[] { 0, 0, w, h }; if (t.GetBlob(ref Aperture, ap, 16, out al) == 0 && al == 16) { int ax = BitConverter.ToInt16(ap, 2), ay = BitConverter.ToInt16(ap, 6), aw = BitConverter.ToInt32(ap, 8), ah = BitConverter.ToInt32(ap, 12); if (ax >= 0 && ay >= 0 && aw > 0 && ah > 0 && ax + aw <= w && ay + ah <= h) area = new[] { ax, ay, aw, ah }; } Marshal.ReleaseComObject(t); }; format();
                if (times[0] > 0) { var none = Guid.Empty; var p = new Var { vt = 20, l = (long)(times[0] * 1e7) }; r.SetCurrentPosition(ref none, ref p); }
                while (o.Px.Count < times.Count && !stop())
                {
                    int i, fl; long time; ISample s; r.ReadSample(First, 0, out i, out fl, out time, out s); if ((fl & 0x20) != 0) format();
                    if (s != null)
                    {
                        if (time / 1e7 >= times[o.Px.Count] - .012)
                        {
                            IBuf b; s.ConvertToContiguousBuffer(out b); IntPtr ptr; int mx, len; b.Lock(out ptr, out mx, out len); if (raw == null || raw.Length != len) raw = new byte[len]; Marshal.Copy(ptr, raw, 0, len); b.Unlock(); Marshal.ReleaseComObject(b);
                            last = Small(raw, area, h, stride, rot, o); while (o.Px.Count < times.Count && time / 1e7 >= times[o.Px.Count] - .012) o.Px.Add(last);
                        }
                        Marshal.ReleaseComObject(s);
                    }
                    if ((fl & 3) != 0) break;   // fin ou erreur
                }
                if (last != null) while (o.Px.Count < times.Count) o.Px.Add(last); return o;
            }
            finally { Marshal.ReleaseComObject(r); }
        }
        static int[] Small(byte[] b, int[] a, int full, int stride, int rot, Frames o)
        {
            int w = a[2], h = a[3], k = Math.Max(1, (int)Math.Round(Math.Min(w, h) / 200.0)), sw = w / k, sh = h / k, st = Math.Abs(stride); bool side = rot == 90 || rot == 270; o.W = side ? sh : sw; o.H = side ? sw : sh; var px = new int[sw * sh];
            for (int y = 0; y < sh; y++) for (int x = 0; x < sw; x++)
            {
                int r = 0, g = 0, l = 0, n = 0, e = Math.Max(1, k / 3); for (int j = 0; j < k; j += e) for (int i = 0; i < k; i += e) { int yy = a[1] + y * k + j; int p = (stride < 0 ? full - 1 - yy : yy) * st + (a[0] + x * k + i) * 4; if (p + 2 >= b.Length) continue; l += b[p]; g += b[p + 1]; r += b[p + 2]; n++; }
                if (n == 0) n = 1; int c = r / n << 16 | g / n << 8 | l / n, X = x, Y = y; if (rot == 90) { X = sh - 1 - y; Y = x; } else if (rot == 180) { X = sw - 1 - x; Y = sh - 1 - y; } else if (rot == 270) { X = y; Y = sw - 1 - x; } px[Y * o.W + X] = c;
            }
            return px;
        }
#if VTEST
        static void Main(string[] a)
        {
            foreach (var f in a) try { var sw = System.Diagnostics.Stopwatch.StartNew(); double d = Seconds(f); var ts = new List<double>(); for (int i = 0; i < 40; i++) ts.Add(1 + i * .1); var r = Read(f, ts, () => false); long ms = sw.ElapsedMilliseconds; string s = "";
                foreach (int n in new[] { 0, 5, 10, 20, 29, 39 }) { long sx = 0, sy = 0, c = 0; for (int i = 0; i < r.Px[n].Length; i++) { int p = r.Px[n][i]; if ((p >> 16 & 255) > 180 && (p & 255) < 100) { sx += i % r.W; sy += i / r.W; c++; } } s += c == 0 ? "- " : sx / c + "," + sy / c + " "; }
                Console.WriteLine(System.IO.Path.GetFileName(f) + " " + d.ToString("0.00") + "s " + r.W + "x" + r.H + " " + r.Px.Count + " images en " + ms + " ms, balle : " + s); } catch (Exception e) { Console.WriteLine(e.Message); }
        }
    }
    public class Frames { public int W, H; public double Seconds; public List<int[]> Px = new List<int[]>();
#endif
    }
}
