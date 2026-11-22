namespace OnlineStore.Web.Data.Migrations;
internal static class MigrationSql
{
    public static string Read(string filename)
    {
        var assembly = typeof(MigrationSql).Assembly;
        using var stream = assembly.GetManifestResourceStream($"OnlineStore.Web.Data.Migrations.Sql.{filename}")
            ?? throw new InvalidOperationException($"Missing embedded migration resource: {filename}");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
