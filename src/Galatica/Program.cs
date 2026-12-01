using Galatica;

try
{
    using var game = new GalaticaGame();
    game.Run();
}
catch (Exception ex)
{
    // Registra falhas fatais (ex.: driver OpenGL ausente) para diagnóstico.
    try
    {
        string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Galatica");
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, "crash.log"), $"{DateTime.Now:O}{Environment.NewLine}{ex}");
    }
    catch (Exception)
    {
        // ignora falhas ao registrar
    }
    throw;
}
