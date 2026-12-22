#define WIN32_LEAN_AND_MEAN
#define DIRECTINPUT_VERSION 0x0800
#include <windows.h>

#include "prompts.h"
#include <Xinput.h>
#include <atomic>
#include <cstdio>
#include <cstring>
#include <cwchar>
#include <gl/GL.h>
#include <gl/GLU.h>
#include <mmsystem.h>
#include <process.h>

enum Style
{
    Keys,
    Xbox,
    PlayStation
};
static Style style = Keys;
static int forced = -1, padOverride = -1;
static bool isSony(DWORD id, const wchar_t *product)
{
    const wchar_t *tags[] = {L"dualshock", L"dualsense", L"playstation", L"ps3",
                             L"ps4",       L"ps5",       L"dual shock",  L"dual sense"};
    if (LOWORD(id) == 0x054c)
        return true;
    for (auto tag : tags)
        if (FindStringOrdinal(FIND_FROMSTART, product, -1, tag, -1, TRUE) >= 0)
            return true;
    return false;
}
static void config()
{
    wchar_t file[MAX_PATH] = {}, val[32] = {};
    if (!GetModuleFileNameW(nullptr, file, MAX_PATH - 20))
        return;
    auto end = wcsrchr(file, L'\\');
    if (!end)
        return;
    wcscpy_s(end + 1, MAX_PATH - (end + 1 - file), L"RallyInput.ini");
    GetPrivateProfileStringW(L"Input", L"Icons", L"Auto", val, 32, file);
    if (!_wcsicmp(val, L"Keyboard"))
        forced = Keys;
    if (!_wcsicmp(val, L"Xbox"))
        forced = Xbox;
    if (!_wcsicmp(val, L"PlayStation"))
        forced = PlayStation;
    GetPrivateProfileStringW(L"Input", L"Gamepad", L"Auto", val, 32, file);
    if (!_wcsicmp(val, L"PlayStation"))
        padOverride = PlayStation;
    if (!_wcsicmp(val, L"Xbox"))
        padOverride = Xbox;
}

static std::atomic<int> requested{Keys}, candidates{0}, matched{0}, updates{0}, lastFormat{0};
static std::atomic<int> gluCalls{0}, glCalls{0}, keyChanges{0}, padChanges{0};
static void choose(int next)
{
    if (requested.exchange(next) != next)
    {
        if (next == Keys)
            ++keyChanges;
        else
            ++padChanges;
    }
}
struct Controls
{
    unsigned buttons, pov;
    int x, y;
};
static Controls state[20];
static bool alive[20];
static Style family[20];
static int axis(int value)
{
    return value > 16000 ? 1 : value < -16000 ? -1 : 0;
}
static bool moved(Controls old, Controls now)
{
    return (now.buttons & ~old.buttons) || (now.pov != 65535 && now.pov != old.pov) || (now.x && now.x != old.x) ||
           (now.y && now.y != old.y);
}
static void submit(int i, Controls c, Style kind, bool active)
{
    if (active && moved(alive[i] ? state[i] : Controls{0, 65535, 0, 0}, c))
        choose(padOverride >= 0 ? padOverride : (int)kind);
    state[i] = c;
    alive[i] = true;
    family[i] = kind;
}
static bool foreground()
{
    DWORD pid = 0;
    GetWindowThreadProcessId(GetForegroundWindow(), &pid);
    return pid == GetCurrentProcessId();
}
static void keyboard()
{
    static const int vk[] = {VK_UP, VK_DOWN, VK_LEFT, VK_RIGHT, VK_RETURN, VK_SPACE, VK_ESCAPE, VK_TAB, VK_BACK,
                             'A',   'W',     'S',     'D',      'Z',       'C',      'Q',       'E',    'R'};
    static unsigned was = 0;
    unsigned now = 0;
    for (unsigned i = 0; i < sizeof(vk) / sizeof(vk[0]); ++i)
        if (GetAsyncKeyState(vk[i]) & 0x8000)
            now |= 1u << i;
    if (now & ~was)
        choose(Keys);
    was = now;
}
static bool rescan = true;
static LRESULT CALLBACK events(HWND h, UINT msg, WPARAM a, LPARAM b)
{
    if (msg == WM_DEVICECHANGE)
        rescan = true;
    return DefWindowProcW(h, msg, a, b);
}
static unsigned __stdcall watch(void *)
{
    SetThreadPriority(GetCurrentThread(), THREAD_PRIORITY_BELOW_NORMAL);
    WNDCLASSW wc = {};
    wc.lpfnWndProc = events;
    wc.hInstance = GetModuleHandleW(nullptr);
    wc.lpszClassName = L"Rally02RControllerEvents";
    RegisterClassW(&wc);
    HWND notification = CreateWindowExW(WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE, wc.lpszClassName, L"", WS_POPUP, 0, 0, 0,
                                        0, nullptr, nullptr, wc.hInstance, nullptr);
    DWORD nextReport = GetTickCount();
    int prev = -1;
    DWORD refresh = GetTickCount();

    wchar_t path[MAX_PATH] = {};
    GetEnvironmentVariableW(L"RALLY_STATUS", path, MAX_PATH);
    while (true)
    {
        DWORD now = GetTickCount();
        bool active = foreground();

        MSG m;
        while (PeekMessageW(&m, notification, 0, 0, PM_REMOVE))
            DispatchMessageW(&m);
        if (!notification && now - refresh >= 10000)
        {
            rescan = true;
            refresh = now;
        }
        bool scan = rescan;
        rescan = false;
        int count = 0;
        for (int i = 0; i < 20; i++)
        {
            if (!alive[i] && !scan)
                continue;
            if (!active && alive[i])
            {
                ++count;
                continue;
            }
            if (i < 4)
            {
                XINPUT_STATE v = {};
                if (XInputGetState(i, &v) != ERROR_SUCCESS)
                {
                    alive[i] = false;
                    continue;
                }
                auto &g = v.Gamepad;
                submit(
                    i,
                    {unsigned(g.wButtons) | (g.bLeftTrigger > 100 ? 65536u : 0) | (g.bRightTrigger > 100 ? 131072u : 0),
                     65535, axis(g.sThumbLX), axis(g.sThumbLY)},
                    Xbox, active);
            }
            else
            {
                JOYINFOEX j = {sizeof(j), JOY_RETURNBUTTONS | JOY_RETURNPOV | JOY_RETURNX | JOY_RETURNY};
                if (joyGetPosEx(i - 4, &j) != JOYERR_NOERROR)
                {
                    alive[i] = false;
                    continue;
                }
                if (!alive[i] || scan)
                {
                    JOYCAPSW caps = {};
                    joyGetDevCapsW(i - 4, &caps, sizeof caps);
                    family[i] = isSony(caps.wMid, caps.szPname) ? PlayStation : Xbox;
                }
                submit(i, {j.dwButtons, j.dwPOV, axis(int(j.dwXpos) - 32768), axis(int(j.dwYpos) - 32768)}, family[i],
                       active);
            }
            ++count;
        }

        if (active)
            keyboard();
        if (!count && active)
            requested.store(Keys);
        if (path[0] && int(now - nextReport) >= 0)
        {
            nextReport = now + 1000;
            int fingerprint = matched.load() + updates.load() * 100 + requested.load() * 10000 + count * 100000 +
                              candidates.load() + keyChanges.load() * 321 + padChanges.load() * 211 +
                              int(gluCalls.load() > 0) + int(glCalls.load() > 0);
            if (prev != fingerprint)
            {
                prev = fingerprint;
                FILE *file = nullptr;
                if (!_wfopen_s(&file, path, L"w") && file)
                {
                    fprintf(file,
                            "Rally 0.2.0\nInput paths: %d\nCurrent prompts: %s\nTexture candidates: %d\nMatched fonts: "
                            "%d\nPrompt updates: %d\nLast format: %x\nGLU uploads: %d\nGL uploads: %d\nKeyboard "
                            "switches: %d\nGamepad switches: %d\n",
                            count,
                            requested.load() == 0   ? "Keyboard"
                            : requested.load() == 1 ? "Xbox"
                                                    : "PlayStation",
                            candidates.load(), matched.load(), updates.load(), lastFormat.load(), gluCalls.load(),
                            glCalls.load(), keyChanges.load(), padChanges.load());
                    fclose(file);
                }
            }
        }
        Sleep(active ? 8 : 100);
    }
}
static void poll()
{
    static bool started = false;
    if (!started)
    {
        started = true;
        config();
        if (forced < 0)
        {
            auto thread = _beginthreadex(nullptr, 0, watch, nullptr, 0, nullptr);
            if (thread)
                CloseHandle((HANDLE)thread);
        }
    }
    style = forced >= 0 ? (Style)forced : (Style)requested.load(std::memory_order_relaxed);
}
struct Atlas
{
    HGLRC context;
    GLuint texture;
    int x, y, shown;
    bool flip, mips;
    BYTE keys[7056];
};
static Atlas fonts[64];

// Identify a known glyph pair by a small fingerprint, never by shipping a font.
// Only the green channel and opacity are used so BGRA and RGBA match equally.
static int identify(unsigned int h)
{
    switch (h)
    {
    case 0xdf9836c7u:
        return 0;
    case 0x64d0a79fu:
        return 0;
    case 0x40657455u:
        return 3;

    default:
        return -1;
    }
}
static bool findGlyph(const BYTE *rgba, Atlas &font)
{
    int kind = -1;
    for (int rev = 0; rev < 2 && kind < 0; rev++)
        for (int y = 213; y <= 228 && kind < 0; y++)
            for (int x = 0; x <= 12; x++)
            {
                unsigned int h = 2166136261u;
                for (int j = 1; j < 28; j += 3)
                    for (int i = 1; i < 63; i += 3)
                    {
                        const auto v = rgba + 4 * (256 * (rev ? 255 - y - j : y + j) + x + i);
                        h = (h ^ (v[3] > 128 ? v[1] / 32 : 0)) * 16777619u;
                    }
                kind = identify(h);
                if (kind >= 0)
                {
                    font.x = x;
                    font.y = rev ? 228 - y : y;
                    font.flip = rev != 0;
                    break;
                }
            }
    if (kind < 0)
        return false;
    font.shown = kind == 3 ? Xbox : Keys;
    if (kind == 3)
    {
        for (int i = 0; i < 28; i++)
            memcpy(font.keys + i * 252, glyphs[0] + (font.flip ? 27 - i : i) * 252, 252);
    }
    else
        for (int i = 0; i < 28; i++)
            memcpy(font.keys + i * 252, rgba + 4 * ((font.y + i) * 256 + font.x), 252);
    return true;
}
static void apply(Atlas &f)
{
    if (f.shown == style)
        return;
    glPushClientAttrib(GL_CLIENT_PIXEL_STORE_BIT);
    glPixelStorei(GL_UNPACK_ALIGNMENT, 1);
    glPixelStorei(GL_UNPACK_ROW_LENGTH, 0);
    glPixelStorei(GL_UNPACK_SKIP_ROWS, 0);
    glPixelStorei(GL_UNPACK_SKIP_PIXELS, 0);
    const BYTE *src = style == Keys ? f.keys : glyphs[style];
    BYTE reversed[7056];
    if (f.flip && style != Keys)
    {
        for (int i = 0; i < 28; i++)
            memcpy(reversed + i * 252, src + (27 - i) * 252, 252);
        src = reversed;
    }
    // The lower mip levels still contain the previous prompt.
    if (f.mips)
        glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_MIN_FILTER, GL_LINEAR);
    glTexSubImage2D(GL_TEXTURE_2D, 0, f.x, f.y, 63, 28, GL_RGBA, GL_UNSIGNED_BYTE, src);
    glPopClientAttrib();
    f.shown = style;
    ++updates;
#ifdef DIAG
    fprintf(stderr, "applied %d to %u at %d %d\n", style, f.texture, f.x, f.y);
#endif
}
static void forget(HGLRC ctx, GLuint name, bool all = false)
{
    for (auto &f : fonts)
        if (f.context == ctx && (all || f.texture == name))
            f.context = nullptr;
}
static void track(GLenum t, GLint level, GLsizei w, GLsizei h, GLint border, GLenum format, GLenum type,
                  const GLvoid *data, bool mips)
{
    if (t != GL_TEXTURE_2D || level)
        return;
    auto ctx = wglGetCurrentContext();
    if (!ctx)
        return;
    GLint id = 0;
    glGetIntegerv(GL_TEXTURE_BINDING_2D, &id);
    forget(ctx, id);
    if (w != 256 || h != 256 || border || !data)
        return;
    ++candidates;
    lastFormat.store(format);
    const BYTE *img = nullptr;
    bool bgra = format == 0x80E1;
    if ((format == GL_RGBA || bgra) && (type == GL_UNSIGNED_BYTE || type == 0x8367))
    {
        GLint stride = 0, rows = 0, pixels = 0;
        glGetIntegerv(GL_UNPACK_ROW_LENGTH, &stride);
        glGetIntegerv(GL_UNPACK_SKIP_ROWS, &rows);
        glGetIntegerv(GL_UNPACK_SKIP_PIXELS, &pixels);
        if ((stride == 0 || stride == 256) && rows == 0 && pixels == 0)
            img = (const BYTE *)data;
    }
    if (!img)
    {
        static BYTE decoded[262144];
        int bytes = type == GL_UNSIGNED_BYTE && format == GL_RGB                             ? 3
                    : (type == 0x8033 || type == 0x8365 || type == 0x8034 || type == 0x8366) ? 2
                                                                                             : 0;
        if (!bytes)
            return;
        GLint stride = 0, rows = 0, pixels = 0;
        glGetIntegerv(GL_UNPACK_ROW_LENGTH, &stride);
        glGetIntegerv(GL_UNPACK_SKIP_ROWS, &rows);
        glGetIntegerv(GL_UNPACK_SKIP_PIXELS, &pixels);
        if ((stride && stride != 256) || rows || pixels)
            return;
        for (int i = 0; i < 65536; i++)
        {
            BYTE *dst = decoded + i * 4;
            if (bytes == 3)
            {
                memcpy(dst, (const BYTE *)data + 3 * i, 3);
                dst[3] = 255;
            }
            else
            {
                unsigned short v = ((const unsigned short *)data)[i];
                if (type == 0x8033 || type == 0x8365)
                    for (int j = 0; j < 4; j++)
                        dst[j] = 17 * ((v >> (type == 0x8033 ? 12 - j * 4 : j * 4)) & 15);
                else
                {
                    for (int j = 0; j < 3; j++)
                        dst[j] = 255 * ((v >> (type == 0x8034 ? 11 - j * 5 : j * 5)) & 31) / 31;
                    dst[3] = type == 0x8034 ? 255 * (v & 1) : 255 * (v >> 15);
                }
            }
        }
        img = decoded;
    }

    for (auto &f : fonts)
        if (!f.context)
        {
            if (findGlyph(img, f))
            {
                ++matched;
                if (bgra && f.shown == Keys)
                    for (int n = 0; n < 7056; n += 4)
                    {
                        BYTE v = f.keys[n];
                        f.keys[n] = f.keys[n + 2];
                        f.keys[n + 2] = v;
                    }
                f.mips = mips;
                f.context = ctx;
                f.texture = id;
                apply(f);
            }
            break;
        }
}
extern "C" void APIENTRY rglTexImage2D(GLenum t, GLint level, GLint fmt, GLsizei w, GLsizei h, GLint border,
                                       GLenum format, GLenum type, const GLvoid *data)
{
    glTexImage2D(t, level, fmt, w, h, border, format, type, data);

    ++glCalls;
    track(t, level, w, h, border, format, type, data, false);
}
extern "C" GLint APIENTRY rgluBuild2DMipmaps(GLenum t, GLint fmt, GLsizei w, GLsizei h, GLenum format, GLenum type,
                                             const GLvoid *data)
{
    GLint err = gluBuild2DMipmaps(t, fmt, w, h, format, type, data);
    ++gluCalls;
    if (!err)
        track(t, 0, w, h, 0, format, type, data, true);
    return err;
}
extern "C" void APIENTRY rglBindTexture(GLenum type, GLuint name)
{
    glBindTexture(type, name);
    poll();
    if (type == GL_TEXTURE_2D)
        for (auto &f : fonts)
            if (f.context && f.texture == name && f.shown != style && f.context == wglGetCurrentContext())
            {
                apply(f);
                break;
            }
}
extern "C" void APIENTRY rglClear(GLbitfield mask)
{
    glClear(mask);
    poll();
    auto ctx = wglGetCurrentContext();
    if (!ctx)
        return;
    GLint old = -1;
    for (auto &f : fonts)
        if (f.context == ctx && f.shown != style)
        {
            if (old == -1)
                glGetIntegerv(GL_TEXTURE_BINDING_2D, &old);
            glBindTexture(GL_TEXTURE_2D, f.texture);
            apply(f);
        }
    if (old != -1)
        glBindTexture(GL_TEXTURE_2D, old);
}
extern "C" void APIENTRY rglDeleteTextures(GLsizei n, const GLuint *ids)
{
    auto ctx = wglGetCurrentContext();
    if (ctx && ids)
        for (int i = 0; i < n; i++)
            forget(ctx, ids[i]);
    glDeleteTextures(n, ids);
}
extern "C" BOOL WINAPI rwglDeleteContext(HGLRC ctx)
{
    forget(ctx, 0, true);
    return wglDeleteContext(ctx);
}
