# REVITCONSTRUCT — Revit 2026

MVP do add-in REVITCONSTRUCT para gerar uma casa térrea retangular diretamente no Revit,
sem abrir o Dynamo.

## Compilação

1. Instale o Visual Studio com o workload **Desenvolvimento para desktop .NET**.
2. Abra `RevitHouseGenerator.csproj`.
3. Compile usando .NET 8.
4. Se necessário, informe o caminho das DLLs:

```bash
dotnet build -p:RevitInstallPath="C:\Program Files\Autodesk\Revit 2026"
```

## Instalação

Edite o caminho de `<Assembly>` no arquivo `.addin` para apontar para o DLL
compilado. Copie o arquivo `.addin` e o DLL para:

`%AppData%\Autodesk\Revit\Addins\2026`

O plugin aparecerá na aba **REVITCONSTRUCT**.

## Importante: Dynamo Python

Os arquivos `.cs` deste projeto são C# e não podem ser colados em um nó
`Python Script` do Dynamo. Para testar a geração pelo Dynamo, use o arquivo
`Dynamo/REVITCONSTRUCT_GerarCasa.py` em um nó configurado para **Python 3**.
No plugin profissional, o código C# é compilado no Visual Studio e carregado
pelo arquivo `.addin`.

## Próxima evolução

O layout atual valida a geração geométrica. A próxima etapa deve substituir as
divisões simplificadas por um motor de ambientes com dimensões mínimas,
posicionar Rooms, portas e janelas e impedir layouts inviáveis antes da
transação do Revit.