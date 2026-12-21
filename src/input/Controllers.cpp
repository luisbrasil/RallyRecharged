// Launcher-only DirectInput enumeration. No polling while playing.
#define WIN32_LEAN_AND_MEAN
#define DIRECTINPUT_VERSION 0x0800
#include <windows.h>
#include <dinput.h>
#include <cstring>

namespace
{
struct Pad
{
    GUID id;
    wchar_t name[MAX_PATH];
};

struct Catalog
{
    Pad *pads;
    int count;
};

BOOL CALLBACK collect(const DIDEVICEINSTANCEW *info, void *context)
{
    auto &list = *static_cast<Catalog *>(context);
    for (int i = 0; i < list.count; ++i)
        if (IsEqualGUID(list.pads[i].id, info->guidInstance))
            return DIENUM_CONTINUE;
    Pad &pad = list.pads[list.count++];
    pad.id = info->guidInstance;
    wcsncpy_s(pad.name, info->tszInstanceName[0] ? info->tszInstanceName : info->tszProductName, _TRUNCATE);
    return list.count < 4 ? DIENUM_CONTINUE : DIENUM_STOP;
}

struct Reader
{
    IDirectInputDevice8W *device;
    BYTE last[128];
    bool ready;
};
Reader readers[4]{};

bool sample(Reader &reader)
{
    if (!reader.device)
        return false;
    DIJOYSTATE2 state{};
    if (FAILED(reader.device->Poll()))
        reader.device->Acquire();
    if (FAILED(reader.device->GetDeviceState(sizeof(state), &state)))
    {
        reader.ready = false;
        return false;
    }
    bool pressed = false;
    for (int i = 0; i < 128; ++i)
        if (reader.ready && (state.rgbButtons[i] & 0x80) && !(reader.last[i] & 0x80))
            pressed = true;
    memcpy(reader.last, state.rgbButtons, sizeof(reader.last));
    reader.ready = true;
    return pressed;
}

HRESULT input(IDirectInput8W **out)
{
    return DirectInput8Create(GetModuleHandleW(nullptr), DIRECTINPUT_VERSION, IID_IDirectInput8W,
                              reinterpret_cast<void **>(out), nullptr);
}
} // namespace

extern "C" void WINAPI StopIdentify()
{
    for (auto &reader : readers)
    {
        if (reader.device)
        {
            reader.device->Unacquire();
            reader.device->Release();
        }
        reader = {};
    }
}

extern "C" int WINAPI ListPads(Pad *pads)
{
    IDirectInput8W *di = nullptr;
    if (!pads || FAILED(input(&di)))
        return -1;
    Catalog list{pads, 0};
    HRESULT result = di->EnumDevices(DI8DEVCLASS_GAMECTRL, collect, &list, DIEDFL_ATTACHEDONLY);
    di->Release();
    return SUCCEEDED(result) ? list.count : -1;
}

extern "C" int WINAPI StartIdentify(HWND owner, const GUID *ids, int count)
{
    StopIdentify();
    IDirectInput8W *di = nullptr;
    if (!owner || !ids || count < 1 || count > 4 || FAILED(input(&di)))
        return 0;
    int active = 0;
    for (int i = 0; i < count; ++i)
    {
        IDirectInputDevice8W *device = nullptr;
        if (FAILED(di->CreateDevice(ids[i], &device, nullptr)))
            continue;
        if (FAILED(device->SetDataFormat(&c_dfDIJoystick2)) ||
            FAILED(device->SetCooperativeLevel(owner, DISCL_NONEXCLUSIVE | DISCL_FOREGROUND)))
        {
            device->Release();
            continue;
        }
        device->Acquire();
        readers[i].device = device;
        sample(readers[i]);
        active |= 1 << i;
    }
    di->Release();
    return active;
}

extern "C" int WINAPI IdentifyPress()
{
    int found = -1;
    for (int i = 0; i < 4; ++i)
        if (sample(readers[i]))
            found = found == -1 ? i : -2;
    return found;
}
