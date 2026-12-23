MSFS Flight Launcher  v1.3
==========================

Gets everything ready for a flight in one go:
  1. Asks what aircraft you're flying and your departure / arrival airports.
  2. Makes sure both airports are in your Community folder. If one isn't,
     it copies it in from your airport storage folder.
  3. Starts the app your aircraft needs (Fenix, etc.) if it isn't running.
  4. Starts the other programs you use every flight, and tells you which
     ones were already running and which are sitting in the system tray.
  5. Press any key to start MSFS from your own shortcut. The launcher closes.
  6. When you're done flying, it offers to take the flight's airports back
     out of Community. They stay in your storage folder.

Every step can be turned off on the Settings tab.

Works with MSFS 2020 and MSFS 2024 (Steam and Microsoft Store / Game Pass).
Needs Windows 10 or 11. Nothing else to install.

New here? Follow FIRST-TIME INSTALL.
Already have an older version? Skip to UPDATING.


WHAT'S IN THE ZIP
-----------------
  MSFS Flight Launcher Setup.exe   Settings window. Run this first.
  MSFS Flight Launcher.bat         The launcher. Run this before each flight.
  README.txt                       This file.
  CHANGELOG.txt                    What changed in each version.
  BUILD.txt                        How the .exe is built, and how to check it.
  SHA256SUMS.txt                   Checksums of the files in this zip.
  source\                          Full source code of the setup tool.

Created later, next to the files above:
  FlightLauncher.ini               Your settings (created when you press Save).
  LastFlight.txt                   Airports used on your last flight, for the
                                   remove step (created by the launcher).

Keep all of them together in the same folder.


FIRST-TIME INSTALL
------------------
  1. Extract the "MSFS Flight Launcher" folder somewhere you own, for
     example Documents.
     Do NOT put it in Program Files or inside your Community folder.

  2. Open "MSFS Flight Launcher Setup.exe".
     If Windows SmartScreen says "Windows protected your PC", click
     "More info" and then "Run anyway" (see NOTES).

  3. Setup tab:
       Folders
         Community folder  - press Auto-detect, or Browse to it.
         Airport storage   - the folder where you keep airports you're not
                             using. Each airport should be its own folder
                             directly inside it.
       Aircraft that need an app
         Name      - anything, e.g. Fenix
         Keywords  - words to look for in the aircraft name you type at the
                     prompt. Separate several with spaces; any one matching
                     counts.
         App .exe  - press Browse and pick the app's .exe
       Programs to open every flight
         Press "+ Add program", or drag .exe files or shortcuts onto the
         list. Untick one to keep it without launching it.

  4. Settings tab:
       Turn off anything you don't need, and pick your MSFS shortcut under
       "Start MSFS" (press Find shortcut, or Browse).

  5. Press Save, or "Save & Launch flight" to go straight to the launcher.

Green box = found. Red = not found. Red .exe path = file not found.


UPDATING
--------
Your settings are kept. They live in FlightLauncher.ini, which is never in
the zip, so nothing in the update can overwrite it.

  1. Close the setup tool and any launcher windows that are open.
  2. Extract the new zip to the same place as your current install, so the
     "MSFS Flight Launcher" folder lands on top of your existing one.
  3. When Windows asks, choose "Replace the files in the destination".
  4. Open "MSFS Flight Launcher Setup.exe". The version number next to the
     title shows the new version. Look through the Settings tab for new
     options (see CHANGELOG.txt), then press Save.
     From v1.3 the setup tool won't save settings the launcher can't use
     safely (for example the same folder for Community and storage). If it
     lists something, fix it and press Save again.

Don't delete the old folder first; that also deletes your settings. If you
want to start completely fresh instead, delete FlightLauncher.ini.


USING IT
--------
Double-click "MSFS Flight Launcher.bat", then answer the questions, e.g.

    What aircraft are you flying? Fenix A320
    Departure airport ICAO: EGLL
    Arrival airport ICAO:   LFPG

When everything is ready it says "Press any key to launch ...". Press a key,
MSFS starts and the launcher window closes.

How airports are matched: any folder whose name contains the ICAO code
counts, e.g. "flytampa-egll-heathrow" matches EGLL. If several folders in
storage match, you're asked which one to copy (or A for all, S to skip).


SETTINGS TAB
------------
  Check airports        Off = no airport questions, nothing is copied.
  Start aircraft apps   Off = no aircraft question, no aircraft apps started.
  Start programs        Off = your program list is skipped.

  Start MSFS
      Pick the shortcut you normally start the sim with: press Find shortcut
      to look on your desktop and Start menu, or Browse to pick it yourself
      (a .lnk or Steam .url shortcut, or the .exe).
      Microsoft Store / Game Pass: drag MSFS from the Start menu onto your
      desktop to make a shortcut, then pick that.
      Turn it off, or leave the shortcut empty, and the launcher just ends
      with "Press any key to continue" instead.

  Remove airports when you're done
      With "Start MSFS" on: the launcher closes when MSFS starts, and a small
      minimized window called "MSFS Flight Launcher - waiting for MSFS to
      close" stays in your taskbar. After you close MSFS it opens a window
      listing this flight's airports. Press R to remove them from Community
      (they stay in storage) or K to keep them. Close the waiting window if
      you don't want to be asked.
      Without it: the launcher window stays open during your flight. When
      you're done, close MSFS, go back to the window and press R, or Q to
      keep them in Community.

  Also remove airports that were already in Community
      Off (default): only airports the launcher copied in are removed, so
      airports you keep in Community permanently are never touched.
      On: all of this flight's airports are removed. Any that aren't in your
      storage folder yet are copied there first, so nothing is lost.

  "Remove last flight's airports now" does the same thing later, for example
  if you closed the launcher window before removing them. It asks before
  removing anything.


SAFETY
------
Airports are copied into Community, never moved. The only thing ever removed
from Community is the remove step above, and only folders that are directly
inside Community. Before removing one, the launcher copies anything that is
missing or newer into your storage folder and then checks that storage has
a full copy. If that check fails, the airport is left where it is. If an
airport in Community is a link (made by an addon linker), only the link is
removed, never the files it points to.

The Community and storage folders must be two different folders, neither
inside the other, and not a whole drive. The launcher and the setup tool
both refuse to run with settings like that.

What the launcher and setup tool do, and don't do:
  * They only read and write FlightLauncher.ini and LastFlight.txt in their
    own folder, copy airport folders between your Community and storage
    folders, and start the programs and the MSFS shortcut you chose.
  * The launcher does its work in its own visible window. It never starts
    hidden helper processes.
  * They need no administrator rights, make no network connections, don't
    change the registry, and don't start with Windows.

MSFS only reads Community when it starts, and keeps the files locked while it
runs. The launcher checks for this and asks you to close MSFS before
removing anything.


NOTES
-----
  * "System tray / background" means the program is running with no visible
    window. A minimized window still counts as "window open".
  * Apps from the Microsoft Store have no normal .exe you can pick, so they
    can't be added as programs.
  * The after-flight window watches for FlightSimulator2024.exe or
    FlightSimulator.exe. If MSFS doesn't start within 20 minutes of pressing
    the key, it stops watching. Use "Remove last flight's airports now" in
    the setup tool instead.
  * Windows SmartScreen or your antivirus may warn about the .exe or .bat
    because they are new and not code-signed. The full source is in the
    source folder, and BUILD.txt explains how to rebuild the .exe yourself
    and check it matches SHA256SUMS.txt. You can also check the download
    with:  Get-FileHash "MSFS Flight Launcher Setup.exe"  in PowerShell.
  * To uninstall, delete the folder.
