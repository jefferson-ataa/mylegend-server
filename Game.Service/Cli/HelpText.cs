using Game.Service.ServiceControl;

namespace Game.Service.Cli;

internal static class HelpText
{
    internal static void Print()
    {
        Console.WriteLine(
            $"""
             Game.Service - LegendOnline game server host

             Usage:
               Game.Service.exe                        Run the game server in console mode
               Game.Service.exe --install [options]    Install the Windows service
               Game.Service.exe --uninstall [options]  Uninstall the Windows service
               Game.Service.exe --import-templates=<dir>
                                                       Migrate the template database and import the
                                                       split tempinfos (the folder with manifest.json)
               Game.Service.exe --import-newbie=<file>
                                                       Migrate the template database and import the
                                                       decompressed newbie.xml (the tutorial nodes)
               Game.Service.exe --create-player=<user> [--nick=<nick>] [--new]
                                                       Create a player with the starter kit (development);
                                                       --new uses the fresh-account kit (novice 0, no buildings)
               Game.Service.exe --help                 Show this help

             Options:
               --name=<name>           Service name (default: {ServiceDefaults.ServiceName})
               --displayName=<name>    Service display name (default: {ServiceDefaults.DisplayName})
               --description=<text>    Service description (install only)

             Console commands:
               /stop                   Stop the server gracefully
             """);
    }
}
