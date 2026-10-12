using Gerenciador_de_Atividades.Helpers;

namespace Gerenciador_de_Atividades.Testes.Helpers;

public class CaminhosAppTests
{
    [Fact]
    public void ArquivoBanco_FicaDentroDaPastaDeDados()
    {
        Assert.StartsWith(CaminhosApp.PastaDados, CaminhosApp.ArquivoBanco);
        Assert.EndsWith("atividades.db", CaminhosApp.ArquivoBanco);
    }

    [Fact]
    public void PastaDados_FicaEmLocalAppData()
    {
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

        Assert.Equal(Path.Combine(localAppData, "GerenciadorAtividades"), CaminhosApp.PastaDados);
    }
}
