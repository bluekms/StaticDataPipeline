using Microsoft.Extensions.Logging.Abstractions;
using ScenarioTest.Managers;

namespace ScenarioTest.Support;

public static class Load
{
    public static Func<Task> Rpg(string csvDir)
    {
        return () => new RpgStaticData(NullLogger.Instance).LoadAsync(csvDir);
    }

    public static Func<Task> School(string csvDir)
    {
        return () => new SchoolStaticData(NullLogger.Instance).LoadAsync(csvDir);
    }

    public static Func<Task> Science(string csvDir)
    {
        return () => new ScienceStaticData(NullLogger.Instance).LoadAsync(csvDir);
    }

    public static Func<Task> ForCsv(string csvDir, string csvFileName)
    {
        var isRpg = csvFileName.StartsWith("Rpg.", StringComparison.Ordinal);
        if (isRpg)
        {
            return Rpg(csvDir);
        }

        return School(csvDir);
    }
}
