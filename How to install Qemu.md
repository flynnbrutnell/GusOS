# Windows

To install [Qemu](https://www.qemu.org/) on <i> Windows </i> you have to follow these simple steps:

# Installers

On <i> Windows </i> you can simply use the installers for [32-bit](https://qemu.weilnetz.de/w32/) and [64-bit](https://qemu.weilnetz.de/w64/) Windows.

# MSYS2

If you dont want to use the <i>Windows</i> Installers then you can also use [MSYS2](https://www.msys2.org/).
Firstly, follow the MSYS2 install procedure. Then update the packages with the <i><b>pacman -Syu</b></i> command.
Now choose the proper command for your system as following:
- For 64 bit Windows 7 or above (in MINGW64):

<i><b>pacman -S mingw-w64-x86_64-qemu</b></i>

- For 64 bit Windows 8.1 or above (in UCRT64):

<i><b>pacman -S mingw-w64-ucrt-x86_64-qemu</b></i>

- 32 bit Windows is not supported.