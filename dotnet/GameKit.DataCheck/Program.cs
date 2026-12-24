using System;

namespace GameKit.DataCheck
{
    internal static class Program
    {
        private static int Main(string[] args)
        {
            return DataCheckCommand.Run(args, Console.Out, Console.Error, Environment.CurrentDirectory, KitFiles.Embedded);
        }
    }
}
