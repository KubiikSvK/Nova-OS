using System;

namespace TestHelper;

internal static class Program
{
    private static int Main(string[] args)
    {
        if (args.Length == 0)
        {
            Console.Out.WriteLine("no-args");
            return 0;
        }

        var command = args[0];

        return command switch
        {
            "echo" => Echo(args),
            "echo-err" => EchoErr(args),
            "echo-both" => EchoBoth(args),
            "partial" => Partial(args),
            "cancel" => Cancel(args),
            "env" => Env(args),
            "exit" => Exit(args),
            "verbatim" => Verbatim(args),
            "slow" => Slow(args),
            _ => UnknownCommand(args)
        };
    }

    private static int Echo(string[] args)
    {
        for (var i = 1; i < args.Length; i++)
        {
            Console.Out.WriteLine(args[i]);
        }

        return 0;
    }

    private static int EchoErr(string[] args)
    {
        for (var i = 1; i < args.Length; i++)
        {
            Console.Error.WriteLine(args[i]);
        }

        return 0;
    }

    private static int EchoBoth(string[] args)
    {
        for (var i = 1; i < args.Length; i++)
        {
            Console.Out.WriteLine(args[i]);
            Console.Error.WriteLine(args[i]);
        }

        return 0;
    }

    private static int Partial(string[] args)
    {
        var count = args.Length > 1 ? int.Parse(args[1]) : 5;
        var delayMs = args.Length > 2 ? int.Parse(args[2]) : 100;

        for (var i = 0; i < count; i++)
        {
            Console.Out.WriteLine($"line-{i}");
            Console.Error.WriteLine($"err-{i}");
            Thread.Sleep(delayMs);
        }

        return 0;
    }

    private static int Cancel(string[] args)
    {
        // Run until cancelled; writes a line periodically so partial output exists.
        var i = 0;
        while (true)
        {
            Console.Out.WriteLine($"running-{i}");
            i++;
            Thread.Sleep(50);
        }
    }

    private static int Env(string[] args)
    {
        for (var i = 1; i < args.Length; i++)
        {
            var value = Environment.GetEnvironmentVariable(args[i]);
            Console.Out.WriteLine($"{args[i]}={value}");
        }

        return 0;
    }

    private static int Exit(string[] args)
    {
        var code = args.Length > 1 ? int.Parse(args[1]) : 0;
        return code;
    }

    private static int Verbatim(string[] args)
    {
        // Echo each argument exactly as received, one per line. No shell interpretation.
        for (var i = 1; i < args.Length; i++)
        {
            Console.Out.WriteLine(args[i]);
        }

        return 0;
    }

    private static int Slow(string[] args)
    {
        var delayMs = args.Length > 1 ? int.Parse(args[1]) : 5000;
        Thread.Sleep(delayMs);
        return 0;
    }

    private static int UnknownCommand(string[] args)
    {
        Console.Error.WriteLine("unknown command");
        return 1;
    }
}