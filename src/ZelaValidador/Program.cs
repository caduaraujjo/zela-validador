using ZelaValidador.Sintaxe;

if (args.Length == 0)
{
    Console.Error.WriteLine("Uso: dotnet run --project src/ZelaValidador -- <arquivo.zela> [--trace]");
    return 2;
}

var caminho = args[0];
var trace = args.Skip(1).Any(a => a == "--trace");

if (!File.Exists(caminho))
{
    Console.Error.WriteLine($"Erro: arquivo \"{caminho}\" nao encontrado.");
    return 2;
}

var linhas = File.ReadAllLines(caminho);
var resultado = Validador.Validar(linhas, trace, trace ? Console.Out : null);

Console.WriteLine(resultado.Mensagem);
return resultado.Valido ? 0 : 1;
