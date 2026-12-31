namespace RadiataTools;

static class TexWin
{
    public static Bitmap ABitmap(byte[] rgba, int w, int h)
    {
        var bm = new Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        var d = bm.LockBits(
            new Rectangle(0, 0, w, h),
            System.Drawing.Imaging.ImageLockMode.WriteOnly,
            System.Drawing.Imaging.PixelFormat.Format32bppArgb
        );
        var bgra = new byte[rgba.Length];
        for (int i = 0; i < rgba.Length; i += 4)
        {
            bgra[i] = rgba[i + 2];
            bgra[i + 1] = rgba[i + 1];
            bgra[i + 2] = rgba[i];
            bgra[i + 3] = rgba[i + 3];
        }
        for (int y = 0; y < h; y++)
            System.Runtime.InteropServices.Marshal.Copy(bgra, y * w * 4, d.Scan0 + y * d.Stride, w * 4);
        bm.UnlockBits(d);
        return bm;
    }
}
