using System;
using Sys = Cosmos.Kernel.System;
using System.Drawing;
using System.Threading;
using System.IO;

using Cosmos.Kernel.System.Graphics;
using Cosmos.Kernel.System.Graphics.Fonts;
using Cosmos.Kernel.System.Input;
using Cosmos.Kernel.HAL.Devices.Storage;
using Cosmos.Kernel.System.FileSystem;
using Cosmos.Kernel.System.FileSystem.Fat;
using Cosmos.Kernel.System.Storage;
using System.Runtime.CompilerServices;
using System.Reflection;
using Microsoft.VisualBasic;

namespace gusOS;

/// <summary>
/// Main kernel class - inherits from Cosmos.Kernel.System.Kernel.
/// </summary>
public class Kernel : Sys.Kernel
{

    private Canvas canvas = null!;
    private Font font = null!;
    private bool desktopmode = false;

    private float version = 0.2f;

    private int mouseX;
    private int mouseY;

    private bool leftclick;
    private bool rightclick;
    private bool middleclick;
    private bool previousLeftClick = false;
    private bool startmenuopen = false;
    private bool TryClickWindow(int id)
    {
        int x = id == 1 ? aboutX : settingsX;
        int y = id == 1 ? aboutY : settingsY;

        bool isOpen = id == 1
            ? aboutwindowopen
            : settingswindowopen;

        if (!isOpen || !IsMouseOver(x, y, windowWidth, windowHeight))
            return false;

        activeWindow = id;

        // Close button
        if (IsMouseOver(x + windowWidth - 40, y + 5, 30, 30))
        {
            if (id == 1)
                aboutwindowopen = false;
            else
                settingswindowopen = false;

            windowDragging = 0;
            return true;
        }

        // Drag title area
        if (IsMouseOver(x, y, windowWidth, 40))
        {
            windowDragging = id;
            dragOffsetX = mouseX - x;
            dragOffsetY = mouseY - y;
        }

        return true;
    }
    private int startmenuX = 10;
    private int startmenuY;
    private int startmenuwidth = 280;
    private int startmenuheight = 350;
    private bool abouthovered = false;
    private bool settingshovered = false;
    private bool shutdownhovered = false;
    private int[] aeroPixels = new int[0];
    private const int windowWidth = 350;
    private const int windowHeight = 250;
    // About window
    private bool aboutwindowopen = false;
    private int aboutX = 180;
    private int aboutY = 120;
    // Settings window
    private bool settingswindowopen = false;
    private int settingsX = 260;
    private int settingsY = 180;
    // Window dragging
    private int windowDragging = 0;
    // 0 = none, 1 = about, 2 = Settings
    private int dragOffsetX;
    private int dragOffsetY;
    // Which window is in front?
    private int activeWindow = 1;
    // File Manager window
    private bool fileManagerOpen = false;
    private int fileMangerX = 220;
    private int fileManagerY = 100;
    private string fileManagerPath = "/mnt";
    private string[] fileManagerEntries = Array.Empty<string>();
    private string fileManagerStatus = "Ready";
    private bool filePreviewOpen = false;
    private string filePreviewName = "";
    private string filePreviewText = "";
    private bool IsMouseOver(int x, int y, int width, int height)
    {
        return mouseX >= x &&
               mouseX < x + width &&
               mouseY >= y &&
               mouseY < y + height;
    }
    private void DrawMenuButton(
        int x,
        int y,
        int width,
        int height,
        string text
    )
    {
        bool hovered = IsMouseOver(
            x, y, width, height
        );

        Color buttonColor;

        if (hovered)
        {
            buttonColor = Color.FromArgb(
                255, 65, 110, 165
            );
        }
        else
        {
            buttonColor = Color.FromArgb(
                255, 45, 50, 65
            );
        }

        canvas.DrawFilledRectangle(
            buttonColor,
            x, y,
            width, height

        );

        canvas.DrawString(
            text,
            font,
            Color.White,
            x + 12,
            y + 12
        );
    }

    private void DrawAeroWindowOnCanvas(
        int x,
        int y,
        int width,
        int height
    )
    {
        // Clip the window to the screen
        int left = Math.Max(0, x);
        int top = Math.Max(0, y);

        int right = Math.Min(canvas.Width, x + width);
        int bottom = Math.Min(canvas.Height, y + height);

        int drawWidth = right - left;
        int drawHeight = bottom - top;

        if (drawWidth <= 0 || drawHeight <= 0)
            return;

        // Allocat only when the window needs more space
        int requiredSize = drawWidth * drawHeight;

        if (aeroPixels.Length < requiredSize)
        {
            aeroPixels = new int[requiredSize];
        }

        // STEP 1: Read the background behind the window
        for (int row = 0; row < drawHeight; row++)
        {
            for (int col = 0; col < drawWidth; col++)
            {
                Color pixel = canvas.GetPointColor(
                    left + col,
                    top + row
                );

                aeroPixels[row * drawWidth + col] = pixel.ToArgb();
            }
        }

        // STEP 2: Apply Aero Glass
        AeroRenderer.DrawAeroWindow(
            aeroPixels,
            drawWidth,
            drawHeight,
            0,
            0,
            drawWidth,
            drawHeight,
            0x55A0D8, // Icy blue tint
            155,       // Transparency
            40        // Title bar height
        );

        // STEP 3: Draw processed pixels back onto Canvas
        for (int row = 0; row < drawHeight; row++)
        {
            for (int col = 0; col < drawWidth; col++)
            {
                int pixel = aeroPixels[row * drawWidth + col];

                canvas.DrawPoint(
                    Color.FromArgb(pixel),
                    left + col,
                    top + row
                );
            }
        }
    }

    private void DrawOneWindow(int x, int y, string title)
    {
        DrawAeroWindowOnCanvas(
            x, y, windowWidth, windowHeight
        );

        // window title
        canvas.DrawString(
            title,
            font,
            Color.White,
            x + 12,
            y + 12
        );

        // Close button
        canvas.DrawFilledRectangle(
            Color.DarkRed,
            x + windowWidth - 40,
            y + 5,
            30,
            30
        );

        canvas.DrawString(
            "X",
            font,
            Color.White,
            x + windowWidth - 30,
            y + 12
        );

        // Window Contents
        if (title == "About GusOS")
        {
            canvas.DrawString(
                "GusOS Desktop",
                font,
                Color.White,
                x + 20,
                y + 80
            );

            canvas.DrawString(
                "Version: " + version,
                font,
                Color.White,
                x + 20,
                y + 110
            );
        }
        else if (title == "Settings")
        {
            canvas.DrawString(
                "GusOS Settings",
                font,
                Color.White,
                x + 20,
                y + 80
            );
        }
    }

    private void DrawWindows()
    {
        // Draw the window behind first
        if (activeWindow == 1)
        {
            if (settingswindowopen)
                DrawOneWindow(settingsX, settingsY, "Settings");

            if (aboutwindowopen)
                DrawOneWindow(aboutX, aboutY, "About GusOS");

        }
        else
        {
            if (aboutwindowopen)
                DrawOneWindow(aboutX, aboutY, "About GusOS");

            if (settingswindowopen)
                DrawOneWindow(settingsX, settingsY, "Settings");
        }
    }

    protected override void BeforeRun()
    {

        canvas = Canvas.GetFullScreen();
        font = PCScreenFont.DefaultFont;

        aboutX = canvas.Width / 2 - windowWidth / 2 - 40;
        aboutY = canvas.Height / 2 - windowHeight / 2 - 20;

        settingsX = canvas.Width / 2 - windowWidth / 2 + 40;
        settingsY = canvas.Height / 2 - windowHeight / 2 + 20;

        // tell mouse screen dimension
        MouseManager.SetScreenSize(
            canvas.Width,
            canvas.Height
        );


        Console.BackgroundColor = ConsoleColor.DarkMagenta;
        Console.Clear();
        Console.ForegroundColor = ConsoleColor.Blue;
        Console.WriteLine("Welcome To GusOS!");
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("Cosmos booted successfully!");
        Console.ForegroundColor = ConsoleColor.White;
        Console.WriteLine("Type 'help' For The List Of Commands.");
    }

    protected override void Run()
    {

        if (desktopmode)
        {
            UpdateDesktop();
            return;
        }

        Console.Write("> ");
        var input = Console.ReadLine();

        mouseX = (int)MouseManager.X;
        mouseY = (int)MouseManager.Y;

        leftclick = MouseManager.LeftButton;

        if (string.IsNullOrEmpty(input))
            return;

        switch (input.ToLower())
        {
            case "help":
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine("===============================================");
                Console.ForegroundColor = ConsoleColor.White;
                Console.WriteLine("  help     - Show this help message");
                Console.WriteLine("  clear    - Clear the screen");
                Console.WriteLine("  install  - Install GusOS Desktop " + version);
                Console.WriteLine("  about    - About GusOS");
                Console.WriteLine("  halt     - Halt the system");
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine("===============================================");
                Console.ForegroundColor = ConsoleColor.White;
                break;

            case "clear":
                Console.Clear();
                Console.BackgroundColor = ConsoleColor.DarkMagenta;
                Console.ForegroundColor = ConsoleColor.White;
                break;

            case "about":
                about();
                break;

            case "install":
                install();
                break;

            case "halt":
                Console.WriteLine("Halting system...");
                Stop();
                break;

            default:
                Console.WriteLine($"\"{input}\" is not a command");
                break;
        }

    }

    private void UpdateDesktop()
    {
        // read current mouse postion
        mouseX = (int)MouseManager.X;
        mouseY = (int)MouseManager.Y;

        // read mouse buttons
        leftclick = MouseManager.LeftButton;
        rightclick = MouseManager.RightButton;
        middleclick = MouseManager.MiddleButton;

        bool newLeftClick = leftclick && !previousLeftClick;

        // move about window
        if (leftclick && windowDragging == 1)
        {
            aboutX = mouseX - dragOffsetX;
            aboutY = mouseY - dragOffsetY;

            aboutX = Math.Max(0,
                        Math.Min(aboutX, canvas.Width - windowWidth));

            aboutY = Math.Max(0,
                        Math.Min(aboutY, canvas.Height - windowHeight));
        }

        // Move Settings Window
        if (leftclick && windowDragging == 2)
        {
            settingsX = mouseX - dragOffsetX;
            settingsY = mouseY - dragOffsetY;

            settingsX = Math.Max(0,
                        Math.Min(settingsX, canvas.Width - windowWidth));

            settingsY = Math.Max(0,
                        Math.Min(settingsY, canvas.Height - windowHeight));
        }

        // Stop dragging after releasing mouse
        if (!leftclick)
        {
            windowDragging = 0;
        }

        if (newLeftClick)
        {
            CheckDesktopButtons();
        }

        previousLeftClick = leftclick;

        // Redraw the desktop
        DrawDesktop();

        // Draw cursor on top
        DrawCursor();

        // Display everything
        canvas.Display();

        // Small delay to avoid running too fast
        Thread.Sleep(15);
    }

    private void CheckDesktopButtons()
    {
        // HOME BUTTON
        if (IsMouseOver(10, canvas.Height - 42, 100, 34))
        {
            startmenuopen = !startmenuopen;
            return;
        }

        // Check the top window first
        if (activeWindow == 1)
        {
            if (TryClickWindow(1)) return;
            if (TryClickWindow(2)) return;
        }
        else
        {
            if (TryClickWindow(2)) return;
            if (TryClickWindow(1)) return;
        }

        // START MENU
        if (startmenuopen)
        {
            int menuX = startmenuX;
            int menuY = canvas.Height - 50 - startmenuheight;

            if (IsMouseOver(menuX + 15, menuY + 75, 250, 40))
            {
                aboutwindowopen = true;
                activeWindow = 1;
                startmenuopen = false;
                return;
            }

            if (IsMouseOver(menuX + 15, menuY + 125, 250, 40))
            {
                settingswindowopen = true;
                activeWindow = 2;
                startmenuopen = false;
                return;
            }

            if (IsMouseOver(menuX + 15, menuY + 235, 250, 40))
            {
                Stop();
                return;
            }

            if (!IsMouseOver(menuX, menuY, startmenuwidth, startmenuheight))
            {
                startmenuopen = false;
            }
        }
    }

    private void about()
    {
        Console.WriteLine("About GusOS:");
        Console.ForegroundColor = ConsoleColor.Black;
        Console.WriteLine("GusOS Is a small OS built by Flynn Brutnell!");
        Console.WriteLine("Type 'clear' to exit this text");
        Console.BackgroundColor = ConsoleColor.DarkMagenta;
        Console.ForegroundColor = ConsoleColor.White;
    }

    private void install()
    {

        desktopmode = true;
        previousLeftClick = false;

    }

    private void DrawDesktop()
    {

        canvas.Clear(Color.DarkBlue);

        // Wallpaper
        canvas.DrawFilledRectangle(
            Color.FromArgb(255, 35, 80, 145),
            0, 0,
            canvas.Width, canvas.Height
        );

        // Top Bar
        canvas.DrawFilledRectangle(
            Color.DarkSlateGray,
            0, 0,
            canvas.Width, 40
        );

        // Desktop Title
        canvas.DrawString(
            "GusOS Desktop",
            font,
            Color.White,
            15, 8
        );

        // Taskbar
        canvas.DrawFilledRectangle(
            Color.Black,
            0, canvas.Height - 50,
            canvas.Width, 50
        );

        // Home Button
        canvas.DrawFilledRectangle(
            Color.DodgerBlue,
            10, canvas.Height - 42,
            100, 34
        );

        canvas.DrawString(
            "Home",
            font,
            Color.White,
            35, canvas.Height - 35
        );

        // Mouse debug information
        canvas.DrawString(
            "x: " + mouseX + "Y: " + mouseY,
            font,
            Color.White,
            15, 50
        );

        canvas.DrawString(
            "Left: " + leftclick +
            " Right: " + rightclick +
            " Middle: " + middleclick,
            font,
            Color.White,
            15, 70
        );

        // Draw Start Menu if open
        if (startmenuopen)
        {
            DrawStartMenu();
        }

        DrawWindows();

    }

    private void DrawCursor()
    {

        // Black cursor outline
        canvas.DrawLine(
            Color.Black,
            mouseX, mouseY,
            mouseX, mouseY + 18
        );

        canvas.DrawLine(
            Color.Black,
            mouseX, mouseY,
            mouseX + 12, mouseY + 12
        );

        canvas.DrawLine(
            Color.Black,
            mouseX, mouseY + 18,
            mouseX + 5, mouseY + 13
        );

        canvas.DrawLine(
            Color.Black,
            mouseX + 5, mouseY + 13,
            mouseX + 9, mouseY + 21
        );

        // White cursor interior
        canvas.DrawLine(
            Color.White,
            mouseX + 1, mouseY + 2,
            mouseX + 1, mouseY + 16
        );

        canvas.DrawLine(
            Color.White,
            mouseX + 1, mouseY + 2,
            mouseX + 9, mouseY + 11);

    }

    private void DrawStartMenu()
    {
        int menuX = startmenuX;

        int menuY =
            canvas.Height - 50 - startmenuheight;

        // Main menu background
        canvas.DrawFilledRectangle(
            Color.FromArgb(255, 35, 40, 52),
            menuX,
            menuY,
            startmenuwidth,
            startmenuheight
        );

        // Menu header
        canvas.DrawFilledRectangle(
            Color.FromArgb(255, 20, 90, 160),
            menuX,
            menuY,
            startmenuwidth,
            55
        );

        canvas.DrawString(
            "GusOS",
            font,
            Color.White,
            menuX + 15,
            menuY + 18
        );

        // Applications heading
        canvas.DrawString(
            "Applications",
            font,
            Color.LightGray,
            menuX + 15,
            menuY + 62
        );

        // About button
        DrawMenuButton(
            menuX + 15,
            menuY + 75,
            250,
            40,
            "About GusOS"
        );

        // Settings button
        DrawMenuButton(
            menuX + 15,
            menuY + 125,
            250,
            40,
            "Settings"
        );

        // Separator
        canvas.DrawLine(
            Color.Gray,
            menuX + 15,
            menuY + 205,
            menuX + 265,
            menuY + 205
        );

        // Shutdown button
        DrawMenuButton(
            menuX + 15,
            menuY + 235,
            250,
            40,
            "Shutdown"
        );
    }

}
