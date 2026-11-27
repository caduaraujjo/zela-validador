using ZelaValidador.Sintaxe;

namespace ZelaValidador.Tests;

/// <summary>
/// Um teste por arquivo em exemplos/, comparando a mensagem realmente
/// produzida pelo validador com a mensagem esperada (ver tabela no README).
/// </summary>
public class ValidadorExemplosTests
{
    private static readonly string ExemplosDir = EncontrarExemplosDir();

    public static TheoryData<string, bool, string> Casos => new()
    {
        { "valido_01_sem_repeticao.zela", true, "Arquivo valido: todos os comandos respeitam as regras." },
        { "valido_02_repeticao_simples.zela", true, "Arquivo valido: todos os comandos respeitam as regras." },
        { "valido_03_blocos_consecutivos.zela", true, "Arquivo valido: todos os comandos respeitam as regras." },
        { "valido_04_aninhado.zela", true, "Arquivo valido: todos os comandos respeitam as regras." },

        { "invalido_01_sem_inicio.zela", false, "Erro na linha 1: o arquivo deve iniciar com INICIO_RONDA." },
        { "invalido_02_comando_desconhecido.zela", false, "Erro na linha 2: comando \"LIMPAR\" desconhecido." },
        { "invalido_03_argumento_ausente.zela", false, "Erro na linha 2: VISTORIAR exige um tipo e um ponto." },
        { "invalido_04_argumento_excedente.zela", false, "Erro na linha 2: FOTOGRAFAR recebeu argumento excedente \"2\"." },
        { "invalido_05_numero_invalido.zela", false, "Erro na linha 2: \"007\" nao e um inteiro positivo valido (zeros a esquerda nao sao permitidos)." },
        { "invalido_06_identificador_invalido.zela", false, "Erro na linha 2: \"1RUA\" nao e um identificador valido (deve comecar com letra A-Z)." },
        { "invalido_07_fechamento_sem_abertura.zela", false, "Erro na linha 3: fechamento de repeticao sem abertura." },
        { "invalido_08_abertura_sem_fechamento.zela", false, "Erro: bloco aberto na linha 2 nao foi encerrado." },
        { "invalido_09_programa_vazio.zela", false, "Erro: arquivo vazio, nenhum comando encontrado." },
        { "invalido_10_bloco_sem_acao.zela", false, "Erro na linha 3: bloco aberto na linha 2 nao possui nenhuma acao." },
        { "invalido_11_opcao_inexistente.zela", false, "Erro na linha 2: \"ATRASADO\" nao e um status valido. Use ABERTO, EM_ANDAMENTO ou RESOLVIDO." },
        { "invalido_12_comando_minusculo.zela", false, "Erro na linha 2: comando \"ir\" desconhecido." },
        { "invalido_13_fim_duplicado.zela", false, "Erro na linha 4: nenhum comando pode aparecer depois de FIM_RONDA." },
        { "invalido_14_repetir_zero.zela", false, "Erro na linha 2: \"0\" nao e um inteiro positivo valido (deve ser maior que zero)." },
        { "invalido_15_sem_fim_ronda.zela", false, "Erro: arquivo terminou sem FIM_RONDA." },
    };

    [Theory]
    [MemberData(nameof(Casos))]
    public void Validar_produz_resultado_esperado(string arquivo, bool esperadoValido, string mensagemEsperada)
    {
        var caminho = Path.Combine(ExemplosDir, arquivo);
        var linhas = File.ReadAllLines(caminho);

        var resultado = Validador.Validar(linhas);

        Assert.Equal(esperadoValido, resultado.Valido);
        Assert.Equal(mensagemEsperada, resultado.Mensagem);
    }

    private static string EncontrarExemplosDir()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidato = Path.Combine(dir.FullName, "exemplos");
            if (Directory.Exists(candidato))
            {
                return candidato;
            }
            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException("Nao foi possivel localizar a pasta 'exemplos' a partir de " + AppContext.BaseDirectory);
    }
}
