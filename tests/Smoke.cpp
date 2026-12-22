#include "Rally.cpp"
#include <cassert>
#include <fstream>
#include <string>
int main()
{
    assert(isSony(0x054c, L"Wireless Controller"));
    assert(isSony(0, L"DualSense"));
    assert(!isSony(0, L"Generic USB"));
    assert(axis(0) == 0 && axis(23000) == 1 && axis(-25000) == -1);
    Controls idle{0, 65535, 0, 0}, held{1, 65535, 0, 0};
    assert(!moved(held, held) && moved(idle, held));
    submit(4, held, Xbox, false);
    assert(requested == Keys);
    submit(4, idle, Xbox, true);
    submit(4, held, Xbox, true);
    assert(requested == Xbox);
    choose(Keys);
    submit(4, held, Xbox, true);
    assert(requested == Keys);
    submit(5, held, PlayStation, true);
    assert(requested == PlayStation);
    static BYTE empty[256 * 256 * 4];
    Atlas atlas{};
    assert(!findGlyph(empty, atlas));
    for (auto &pair : glyphs)
    {
        int visible = 0;
        for (int i = 3; i < 7056; i += 4)
            visible += pair[i] != 0;
        assert(visible > 250);
    }
    auto lib = LoadLibraryW(L"Rally021.dll");
    assert(lib);
    std::ifstream defs("../src/graphics/Rally021.def");
    std::string line;
    int n = 0;
    while (std::getline(defs, line))
    {
        auto pos = line.find('=');
        if (pos == std::string::npos)
            continue;
        auto first = line.find_first_not_of(" \t");
        assert(GetProcAddress(lib, line.substr(first, pos - first).c_str()));
        n++;
    }
    assert(n == 76);
    puts("Input, prompt generation and 76 graphics exports passed.");
}
