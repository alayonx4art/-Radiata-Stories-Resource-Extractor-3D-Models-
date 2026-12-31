using System.Runtime.InteropServices;

namespace RadiataTools;

// Visor 3D nativo con OpenGL 1.1 (opengl32.dll de Windows), sin navegador.
static class GL
{
    const string L = "opengl32.dll";
    public const int COLOR_BUFFER_BIT = 0x4000;
    public const int DEPTH_BUFFER_BIT = 0x100;
    public const int DEPTH_TEST = 0x0B71;
    public const int TEXTURE_2D = 0x0DE1;
    public const int TRIANGLES = 4;
    public const int LINES = 1;
    public const int PROJECTION = 0x1701;
    public const int MODELVIEW = 0x1700;
    public const int RGBA = 0x1908;
    public const int UNSIGNED_BYTE = 0x1401;
    public const int TEXTURE_MIN_FILTER = 0x2801;
    public const int TEXTURE_MAG_FILTER = 0x2800;
    public const int LINEAR = 0x2601;
    public const int NEAREST = 0x2600;
    public const int TEXTURE_WRAP_S = 0x2802;
    public const int TEXTURE_WRAP_T = 0x2803;
    public const int REPEAT = 0x2901;
    public const int ALPHA_TEST = 0x0BC0;
    public const int GREATER = 0x0204;
    public const int COMPILE = 0x1300;
    public const int CULL_FACE = 0x0B44;
    public const int LEQUAL = 0x0203;
    public const int BLEND = 0x0BE2;
    public const int SRC_ALPHA = 0x0302;
    public const int ONE = 1;
    public const int ONE_MINUS_SRC_ALPHA = 0x0303;
    public const int UNPACK_ALIGNMENT = 0x0CF5;

    [DllImport(L, EntryPoint = "glClear")]
    public static extern void Clear(int m);

    [DllImport(L, EntryPoint = "glClearColor")]
    public static extern void ClearColor(float r, float g, float b, float a);

    [DllImport(L, EntryPoint = "glEnable")]
    public static extern void Enable(int c);

    [DllImport(L, EntryPoint = "glDisable")]
    public static extern void Disable(int c);

    [DllImport(L, EntryPoint = "glReadPixels")]
    public static extern void ReadPixels(int x, int y, int w, int h, int f, int t, byte[] p);

    [DllImport(L, EntryPoint = "glViewport")]
    public static extern void Viewport(int x, int y, int w, int h);

    [DllImport(L, EntryPoint = "glMatrixMode")]
    public static extern void MatrixMode(int m);

    [DllImport(L, EntryPoint = "glLoadIdentity")]
    public static extern void LoadIdentity();

    [DllImport(L, EntryPoint = "glFrustum")]
    public static extern void Frustum(double l, double r, double b, double t, double n, double f);

    [DllImport(L, EntryPoint = "glTranslatef")]
    public static extern void Translatef(float x, float y, float z);

    [DllImport(L, EntryPoint = "glRotatef")]
    public static extern void Rotatef(float a, float x, float y, float z);

    [DllImport(L, EntryPoint = "glScalef")]
    public static extern void Scalef(float x, float y, float z);

    [DllImport(L, EntryPoint = "glPushMatrix")]
    public static extern void PushMatrix();

    [DllImport(L, EntryPoint = "glPopMatrix")]
    public static extern void PopMatrix();

    [DllImport(L, EntryPoint = "glMultMatrixf")]
    public static extern void MultMatrixf(float[] m);

    [DllImport(L, EntryPoint = "glBegin")]
    public static extern void Begin(int m);

    [DllImport(L, EntryPoint = "glEnd")]
    public static extern void End();

    [DllImport(L, EntryPoint = "glVertex3f")]
    public static extern void Vertex3f(float x, float y, float z);

    [DllImport(L, EntryPoint = "glTexCoord2f")]
    public static extern void TexCoord2f(float u, float v);

    [DllImport(L, EntryPoint = "glColor4f")]
    public static extern void Color4f(float r, float g, float b, float a);

    [DllImport(L, EntryPoint = "glDepthMask")]
    public static extern void DepthMask(byte f);

    [DllImport(L, EntryPoint = "glColor3f")]
    public static extern void Color3f(float r, float g, float b);

    [DllImport(L, EntryPoint = "glGenTextures")]
    public static extern void GenTextures(int n, int[] t);

    [DllImport(L, EntryPoint = "glDeleteTextures")]
    public static extern void DeleteTextures(int n, int[] t);

    [DllImport(L, EntryPoint = "glBindTexture")]
    public static extern void BindTexture(int t, int id);

    [DllImport(L, EntryPoint = "glTexImage2D")]
    public static extern void TexImage2D(int t, int l, int f, int w, int h, int b, int fo, int ty, byte[] p);

    [DllImport(L, EntryPoint = "glTexParameteri")]
    public static extern void TexParameteri(int t, int p, int v);

    [DllImport(L, EntryPoint = "glPixelStorei")]
    public static extern void PixelStorei(int p, int v);

    [DllImport(L, EntryPoint = "glAlphaFunc")]
    public static extern void AlphaFunc(int f, float r);

    [DllImport(L, EntryPoint = "glDepthFunc")]
    public static extern void DepthFunc(int f);

    [DllImport(L, EntryPoint = "glBlendFunc")]
    public static extern void BlendFunc(int s, int d);

    [DllImport(L, EntryPoint = "glGenLists")]
    public static extern int GenLists(int n);

    [DllImport(L, EntryPoint = "glNewList")]
    public static extern void NewList(int l, int m);

    [DllImport(L, EntryPoint = "glEndList")]
    public static extern void EndList();

    [DllImport(L, EntryPoint = "glCallList")]
    public static extern void CallList(int l);

    [DllImport(L, EntryPoint = "glDeleteLists")]
    public static extern void DeleteLists(int l, int n);

    [DllImport(L, EntryPoint = "glLineWidth")]
    public static extern void LineWidth(float w);

    [DllImport(L, EntryPoint = "glFinish")]
    public static extern void Finish();

    [DllImport(L, EntryPoint = "wglCreateContext")]
    public static extern IntPtr wglCreateContext(IntPtr dc);

    [DllImport(L, EntryPoint = "wglMakeCurrent")]
    public static extern bool wglMakeCurrent(IntPtr dc, IntPtr rc);

    [DllImport(L, EntryPoint = "wglDeleteContext")]
    public static extern bool wglDeleteContext(IntPtr rc);

    [DllImport("gdi32.dll")]
    public static extern int ChoosePixelFormat(IntPtr dc, ref PFD p);

    [DllImport("gdi32.dll")]
    public static extern bool SetPixelFormat(IntPtr dc, int f, ref PFD p);

    [DllImport("gdi32.dll")]
    public static extern bool SwapBuffers(IntPtr dc);

    [DllImport("user32.dll")]
    public static extern IntPtr GetDC(IntPtr h);

    [DllImport("user32.dll")]
    public static extern int ReleaseDC(IntPtr h, IntPtr dc);

    [StructLayout(LayoutKind.Sequential)]
    public struct PFD
    {
        public ushort nSize,
            nVersion;
        public uint dwFlags;
        public byte iPixelType;
        public byte cColorBits;
        public byte cRedBits;
        public byte cRedShift;
        public byte cGreenBits;
        public byte cGreenShift;
        public byte cBlueBits;
        public byte cBlueShift;
        public byte cAlphaBits;
        public byte cAlphaShift;
        public byte cAccumBits;
        public byte cAccumRedBits;
        public byte cAccumGreenBits;
        public byte cAccumBlueBits;
        public byte cAccumAlphaBits;
        public byte cDepthBits;
        public byte cStencilBits;
        public byte cAuxBuffers;
        public byte iLayerType;
        public byte bReserved;
        public uint dwLayerMask;
        public uint dwVisibleMask;
        public uint dwDamageMask;
    }
}
