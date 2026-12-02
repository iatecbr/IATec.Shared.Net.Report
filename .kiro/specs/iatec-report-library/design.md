# Design Técnico — iatec-report-library

## Overview

A `iatec-report-library` será uma solution .NET 10 (`net10.0`) composta por quatro Class Libraries publicáveis, um projeto de testes e um projeto de exemplos. O desenho preserva do sistema Laravel atual o layout padrão com logo, título, corpo, rodapé e paginação, mas substitui Blade, CSS e Dompdf por um modelo lógico tipado e um adaptador QuestPDF. QuestPDF é detalhe interno de `IATec.Shared.Net.Report.QuestPdf`: nenhum contrato dos demais pacotes expõe assemblies, namespaces, tipos ou delegates do renderizador.

### Objetivos

- oferecer uma API pública estável para definição e geração de relatórios PDF;
- separar contratos, fluxo de aplicação, renderização e transporte HTTP;
- suportar bytes e stream sem duplicar regras de relatório;
- aplicar localização e acesso seguro a assets locais ou remotos;
- produzir quatro pacotes NuGet versionados e publicados independentemente;
- tornar arquitetura, API, compatibilidade, documentação, licenças e releases verificáveis pela CI.

### Fora de escopo

- interpretar HTML, Blade ou CSS existente em tempo de execução;
- aceitar CSS, HTML arbitrário, expressões QuestPDF ou dicionários livres de propriedades visuais na Public_API;
- fornecer editor visual de relatórios;
- armazenar relatórios gerados;
- selecionar automaticamente a modalidade jurídica de licença QuestPDF para o consumidor.

### Premissas e limites

- `net10.0` é o único Target Framework inicial dos seis projetos e sua sustentação será registrada na matriz de compatibilidade. Uma troca de TFM segue a política SemVer de cada pacote.
- O PDF é o único formato da primeira versão; `ReportOutputKind` define transporte (`Bytes` ou `Stream`), não formato de documento.
- Uma definição é imutável durante uma geração. Registry, catálogos de localização, temas e políticas são construídos no startup e lidos concorrentemente.
- Limites de identificadores, assets, redirects e timeout são inclusivos conforme os requisitos.
- Todos os métodos assíncronos recebem `CancellationToken` como último parâmetro e não convertem cancelamento em sucesso.

### Pesquisa que orienta o desenho

- O Central Package Management centraliza versões em `Directory.Packages.props`, adequado à solution com seis projetos ([documentação NuGet](https://learn.microsoft.com/en-us/nuget/consume-packages/Central-Package-Management)).
- A validação de pacote do SDK permite comparar um pacote novo com uma versão estável por `PackageValidationBaselineVersion`, formando o gate de compatibilidade binária ([Baseline Package Validator](https://learn.microsoft.com/en-us/dotnet/fundamentals/apicompat/package-validation/baseline-version-validator)).
- Builds determinísticos e Source Link dão rastreabilidade entre binário e commit com suporte integrado pelo SDK .NET ([Source Link](https://learn.microsoft.com/en-us/dotnet/standard/library-guidance/sourcelink)).
- Pacotes de símbolos modernos usam `.snupkg` com `IncludeSymbols` e `SymbolPackageFormat=snupkg` ([documentação NuGet](https://learn.microsoft.com/en-us/nuget/create-packages/symbol-packages-snupkg)).
- Azure Pipelines publica em Azure Artifacts ou registros externos e permite reter artifacts do run; uma lease explícita será usada nos runs de release com falha para assegurar pelo menos 30 dias ([publicação NuGet](https://learn.microsoft.com/en-us/azure/devops/pipelines/artifacts/nuget?view=azure-devops), [retenção de runs](https://learn.microsoft.com/en-us/azure/devops/pipelines/build/run-retention?view=azure-devops)).
- QuestPDF exige seleção explícita entre modalidades de licença suportadas; a escolha é responsabilidade jurídica do consumidor e será exigida na configuração ([configuração](https://account.questpdf.com/license/configuration.html), [guia oficial](https://www.questpdf.com/license/guide.html)).
- `global.json` permite fixar a versão completa do SDK e controlar `rollForward`/pré-releases; a baseline usará `rollForward: disable` e `allowPrerelease: false` ([global.json](https://learn.microsoft.com/en-us/dotnet/core/tools/global-json)).
- Lockfiles de `PackageReference` e restore em modo bloqueado permitem detectar qualquer divergência entre declarações e grafo resolvido; inconsistência deve falhar, não regenerar silenciosamente o lockfile ([lock de dependências](https://learn.microsoft.com/en-us/nuget/consume-packages/package-references-in-project-files#locking-dependencies), [restore locked inconsistente](https://learn.microsoft.com/en-us/nuget/reference/errors-and-warnings/nu1004)).
- Ferramentas locais podem ser compartilhadas por manifesto versionado, e `dotnet format --verify-no-changes` verifica a formatação sem reescrever arquivos na CI ([local tools](https://learn.microsoft.com/en-us/dotnet/core/tools/global-tools#install-a-local-tool), [dotnet format](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-format)).

Conteúdo das fontes foi reformulado para conformidade com restrições de licenciamento.

### Decisões principais e alternativas

| Decisão | Escolha | Alternativa rejeitada | Razão |
|---|---|---|---|
| Modelo de relatório | árvore lógica imutável e tipada | HTML/CSS, Blade ou propriedades livres | elimina injeção de marcação, mantém renderizador substituível e torna validação determinística |
| Renderização | porta `IReportRenderer` e adaptador QuestPDF | QuestPDF diretamente no Core | protege contratos e permite renderer alternativo sem carregar QuestPDF |
| Saída | renderer escreve em `Stream`; Core adapta bytes com `MemoryStream` | dois métodos de renderização | um único caminho evita divergência entre bytes e stream |
| Registry | snapshot imutável, identificador ordinal | service locator mutável por requisição | resolução concorrente previsível e conflito detectado no registro |
| Localização | chaves na definição e resolução em lote | chamadas de localização durante composição visual | preserva a ordem do pipeline e permite reportar todas as chaves ausentes antes da renderização |
| Assets | identificador lógico validado, providers com política | caminho/URL fornecido pela definição | impede path traversal, SSRF por URL arbitrária e vazamento de origem |
| HTTP streaming | resultado dedicado sobre `HttpResponse.Body` | materializar sempre em bytes | mantém suporte a documentos grandes e distingue falha antes/depois do início da resposta |
| Versionamento | manifesto de versões por pacote + classificador automatizado | versão única da solution | atende SemVer independente e publicação seletiva |
| Changelog | um `CHANGELOG.md` validado por pacote | changelog monolítico | apresenta somente impacto do pacote consumido |
| Reprodutibilidade | SDK e dependências fixos, duas builds limpas e comparação SHA-256 | confiar apenas em `Deterministic=true` | comprova também `.nupkg` e `.snupkg`, não apenas assemblies |
| Compatibilidade .NET Framework | suporte a `net481` via projeto `IATec.Report.Framework` | multi-TFM (`net10.0;net481`) nos projetos principais | mantém `net10.0` único nos 6 projetos principais; compatibilidade isolada em projeto à parte |

## Architecture

### Estrutura física da solution

```text
iatec-report-library.sln
├── global.json
├── Directory.Build.props
├── Directory.Build.targets
├── Directory.Packages.props
├── NuGet.config
├── LICENSE
├── THIRD-PARTY-NOTICES.md
├── docs/
│   ├── compatibility-matrix.md
│   └── api/
├── eng/
│   ├── versions.json
│   ├── package-paths.json
│   ├── allowed-licenses.json
│   ├── dependency-inventory.json
│   ├── release-decisions/
│   └── scripts/
├── src/
│   ├── IATec.Shared.Net.Report.Abstractions/
│   │   ├── Models/ ├── Requests/ ├── Results/ ├── Interfaces/
│   │   ├── README.md └── CHANGELOG.md
│   ├── IATec.Shared.Net.Report.Core/
│   │   ├── Generation/ ├── Registry/ ├── Validation/ ├── Localization/ ├── Assets/
│   │   ├── README.md └── CHANGELOG.md
│   ├── IATec.Shared.Net.Report.QuestPdf/
│   │   ├── Documents/ ├── Components/ ├── Themes/ ├── Renderers/ ├── Configuration/
│   │   ├── README.md └── CHANGELOG.md
│   └── IATec.Shared.Net.Report.AspNetCore/
│       ├── DependencyInjection/ ├── HttpResults/
│       ├── README.md └── CHANGELOG.md
├── tests/IATec.Shared.Net.Report.Tests.NetCore/
└── samples/IATec.Shared.Net.Report.Samples/
```

As áreas listadas são os únicos diretórios funcionais de primeiro nível dentro de cada projeto; arquivos de projeto, README, changelog e metadados não contam como áreas funcionais. Todos os seis projetos declaram exclusivamente `net10.0`; `IATec.Shared.Net.Report.AspNetCore` contém exatamente uma `FrameworkReference` para `Microsoft.AspNetCore.App`, disponibilizando ASP.NET Core 10 sem adicionar referência de pacote runtime. `Tests` contém suites por preocupação, e `Samples` é uma aplicação ASP.NET Core 10 executável com cenários de bytes, stream, layout/tema, fallback e asset autorizado.

### Direção de dependências

```mermaid
graph LR
    A[IATec.Shared.Net.Report.Abstractions]
    C[IATec.Shared.Net.Report.Core]
    Q[IATec.Shared.Net.Report.QuestPdf]
    W[IATec.Shared.Net.Report.AspNetCore]
    T[IATec.Shared.Net.Report.Tests.NetCore]
    S[IATec.Shared.Net.Report.Samples]
    C --> A
    Q --> A
    Q --> C
    W --> A
    W --> C
    S --> A
    S --> C
    S --> Q
    S --> W
    T --> A
    T --> C
    T --> Q
    T --> W
    T --> S
```

Regras negativas são tão importantes quanto as setas: Abstractions não referencia nenhum projeto; Core não referencia QuestPdf/AspNetCore/Tests/Samples; QuestPdf e AspNetCore não se referenciam. Um teste de arquitetura lê os `ProjectReference` e a metadata pública dos assemblies, compara com essa matriz e falha para qualquer aresta não permitida ou referência QuestPDF fora do adapter.

### Fluxo de geração

```mermaid
sequenceDiagram
    actor Consumer
    participant P as GenerationPipeline
    participant V as RequestValidator
    participant R as ReportRegistry
    participant L as LocalizationService
    participant A as AssetProvider
    participant X as IReportRenderer
    Consumer->>P: GenerateAsync(request, cancellationToken)
    P->>V: validar todos os campos/opções/stream
    alt inválida
        V-->>P: erros ordenados
        P-->>Consumer: ReportFailure(Validation)
    else válida
        P->>R: resolver identifier + data type
        R-->>P: definição única
        P->>P: criar ReportDocument lógico
        P->>L: resolver chaves em lote
        L-->>P: catálogo localizado
        P->>A: resolver assets distintos em lote
        A-->>P: conteúdo autorizado
        P->>X: RenderAsync(resolvedDocument, destination)
        X-->>P: RenderReceipt
        P-->>Consumer: ReportSuccess
    end
```

A ordem é invariável: **Validation → Definition → Localization → Assets → Rendering**. Cada transição exige sucesso da etapa anterior; o token é verificado antes e depois de toda chamada externa. A resolução da definição inclui localizar uma única registration e materializar a árvore lógica a partir dos dados; não realiza I/O, localização nem leitura de asset.

### Fluxo de configuração e HTTP

```mermaid
flowchart TD
    Add[AddIATecReports] --> Core[Core services + registry]
    Add --> Loc[Localization options]
    Add --> Assets[Asset policy/providers]
    Add --> Renderer[UseRenderer ou UseQuestPdf]
    Renderer --> ValidateOnStart[Startup validation]
    Core --> ValidateOnStart
    Loc --> ValidateOnStart
    Assets --> ValidateOnStart
    ValidateOnStart -->|válido| Ready[Aplicação aceita requests]
    ValidateOnStart -->|inválido| Fail[Startup falha com opções identificadas]
    Ready --> Result[ReportHttpResult]
    Result -->|bytes/sucesso| H200[200 application/pdf]
    Result -->|erro antes de iniciar| H4xx5xx[400/404/422/500]
    Result -->|stream falha após iniciar| Abort[aborta resposta; nunca sinaliza sucesso]
```

## Compatibilidade .NET Framework

Esta solution mantém `net10.0` como o único Target Framework dos seis projetos principais (`Abstractions`, `Core`, `QuestPdf`, `AspNetCore`, `Tests`, `Samples`), conforme requisito 22 do `requirements.md`. A compatibilidade com .NET Framework é provida por um projeto à parte:

- **Projeto `IATec.Report.Framework`** (target `net481`): contém polyfills, helper `Guard`, `ImmutableSet<T>` portátil e código `#if NET481` para que o QuestPDF e outras dependências modernas compilem no .NET Framework 4.8.1.
- **Por que projeto à parte?** Respeita o requisito 22 (único TFM nos 6 projetos) e isola o código de compatibilidade, evitando multi-TFM em projetos publicáveis que quebraria a allowlist de referências, o Central Package Management e o `FrameworkReference` do AspNetCore.
- **Quando usar**: consumidores com estate Windows 10/11 (`net481`) podem adicionar referência a `IATec.Report.Framework` e usar os polyfills/Guard. Estate com Windows Server 2016/2019 deve usar `net48` (máximo desse ambiente).
- **Polyfills incluídos**: `IsExternalInit`, `RequiredMember`, e estruturas .NET 6+ backported para `net481`.
- **Helper `Guard`**: substituto de `ThrowIfNull` com mensagens estruturadas e códigos de erro estáveis, usado nos projetos que visam `net481` quando necessário.
- **`ImmutableSet<T>` portátil**: substituto próprio para `System.Collections.Frozen.FrozenSet<T>` (não disponível no .NET Framework); definido neste projeto para controle total sem dependência de pacote NuGet com restrições de TFM.
- **Projetos .NET Framework**: build/validação locais em Windows; execução de testes .NET Framework requer ambiente Windows com .NET Framework 4.8.1 instalado. Build em macOS/Linux é possível para código #if-condicional, mas testes de execução exigem Windows.

```mermaid
graph LR
    F[IATec.Report.Framework (net481)]
    A[IATec.Shared.Net.Report.Abstractions (net10.0)]
    C[IATec.Shared.Net.Report.Core (net10.0)]
    Q[IATec.Shared.Net.Report.QuestPdf (net10.0)]
    W[IATec.Shared.Net.Report.AspNetCore (net10.0)]
    T[IATec.Shared.Net.Report.Tests.NetCore (net10.0)]
    S[IATec.Shared.Net.Report.Samples (net10.0)]
    F -->|polyfills/Guard| A
    F -->|polyfills/Guard| C
    F -->|polyfills/Guard| Q
```

## Components and Interfaces

As assinaturas abaixo são indicativas do contrato pretendido; nomes finais podem ser ajustados sem alterar os limites arquiteturais. Todos os tipos mostrados fora da seção QuestPDF pertencem a Abstractions ou Core e usam apenas tipos próprios ou da plataforma .NET.

### IATec.Shared.Net.Report.Abstractions

#### Identidade, requisição e resultado

```csharp
public readonly record struct ReportIdentifier
{
    public string Value { get; }
    public static bool TryCreate(string? value, out ReportIdentifier identifier, out ValidationError? error);
}

public sealed record ReportRequest<TData>(
    ReportIdentifier ReportId,
    TData Data,
    CultureInfo? Culture,
    ReportOutputTarget Output,
    ReportRenderOptions Options);

public abstract record ReportOutputTarget
{
    public sealed record Bytes : ReportOutputTarget;
    public sealed record Stream(Stream Destination) : ReportOutputTarget;
}

public abstract record ReportResult
{
    public sealed record Success(
        string FileName,
        string MediaType,
        ReportContent Content) : ReportResult;

    public sealed record Failure(
        IReadOnlyList<PipelineStageError> Errors) : ReportResult;
}

public abstract record ReportContent
{
    public sealed record Bytes(ReadOnlyMemory<byte> Value) : ReportContent;
    public sealed record Stream(long BytesWritten) : ReportContent;
}
```

`ReportRequest<TData>` é imutável. `ReportResult.Success` é impossível sem nome de arquivo, `application/pdf` e conteúdo coerente com o target. Stream nunca é devolvido nem encerrado pela biblioteca; o sucesso informa apenas bytes escritos. Erros de construção de identificadores também são representáveis sem exceção de domínio.

#### Definições e árvore lógica

```csharp
public interface IReportDefinition
{
    Type DataType { get; }
    ReportDocument Create(object data);
}

public interface IReportDefinition<in TData> : IReportDefinition
{
    ReportDocument Create(TData data);
}

public sealed record ReportDocument(
    DocumentMetadata Metadata,
    IReadOnlyList<ReportBlock> Body,
    IReadOnlySet<LocalizationKey> LocalizationKeys,
    IReadOnlySet<AssetIdentifier> AssetIdentifiers);

public abstract record ReportBlock;
public sealed record TextBlock(LocalizedText Text, TextRole Role) : ReportBlock;
public sealed record TableBlock(
    IReadOnlyList<TableColumn> Columns,
    IReadOnlyList<TableRow> Rows,
    TableOptions Options) : ReportBlock;
public sealed record ImageBlock(AssetIdentifier Asset, ImageFit Fit, OptionalSize Size) : ReportBlock;
public sealed record StackBlock(IReadOnlyList<ReportBlock> Children, SpacingToken Gap) : ReportBlock;
public sealed record PageBreakBlock : ReportBlock;
```

A árvore oferece somente elementos e opções fechadas, validadas e semanticamente relevantes: papéis tipográficos, tokens de espaçamento, alinhamento, orientação, tamanhos de página, bordas predefinidas e cores tipadas. Não haverá `Style(string)`, HTML, CSS, JavaScript, raw QuestPDF, reflection callback, `Action<TContainer>` nem `IDictionary<string, object>` na Public_API. Extensão visual exige novo tipo/versionamento explícito.

#### Portas públicas

```csharp
public interface IReportRegistry
{
    RegistrationResult Register<TData>(ReportIdentifier id, IReportDefinition<TData> definition);
    DefinitionResolution Resolve(ReportIdentifier id, Type suppliedDataType);
    RegistrationResult Remove(ReportIdentifier id);
    RegistrationResult Replace<TData>(ReportIdentifier id, IReportDefinition<TData> definition);
}

public interface ILocalizationService
{
    ValueTask<LocalizationResult> ResolveAsync(
        IReadOnlySet<LocalizationKey> keys,
        CultureInfo? requestedCulture,
        CancellationToken cancellationToken = default);
}

public interface IAssetProvider
{
    ValueTask<AssetResolution> GetAsync(
        AssetIdentifier identifier,
        CancellationToken cancellationToken = default);
}

public interface IReportRenderer
{
    ValueTask<RenderReceipt> RenderAsync(
        ResolvedReportDocument document,
        Stream destination,
        CancellationToken cancellationToken = default);
}

public interface IReportGenerator
{
    ValueTask<ReportResult> GenerateAsync<TData>(
        ReportRequest<TData> request,
        CancellationToken cancellationToken = default);
}
```

`ResolvedReportDocument` contém texto já localizado e assets já carregados, mas nunca caminhos/URLs. Isso permite renderer alternativo sem QuestPDF. Todas as coleções retornadas são read-only e têm ordem estável onde observável.

### IATec.Shared.Net.Report.Core

#### Generation

`ReportGenerationPipeline` implementa `IReportGenerator` como uma máquina de estados linear. Um `PipelineExecutionContext` interno carrega somente resultados aprovados da etapa anterior. Não há `catch (Exception)` que continue: exceções esperadas viram um erro sanitizado da etapa; `OperationCanceledException` com o token solicitado é propagada até a borda apropriada e jamais vira sucesso; exceções fatais de processo não são interceptadas.

Para `Bytes`, o Core cria um `MemoryStream`, renderiza uma vez e materializa exatamente seu conteúdo. Para `Stream`, valida `CanWrite`, registra `initialPosition` somente se `CanSeek`, envolve o destino em `NonDisposingWriteStream` e renderiza na posição atual. O wrapper bloqueia `Dispose/Close`, mas delega escrita e flush. A biblioteca nunca reposiciona, fecha ou descarrega o stream do consumidor. Bytes anteriores à posição inicial não são tocados. Falha de escrita produz erro de Rendering e pode deixar prefixo parcial depois da posição inicial; essa possibilidade é documentada, sem afirmar sucesso.

#### Registry

`ReportRegistry` usa comparação `StringComparer.Ordinal`, valida comprimento 1–128 e publica snapshots imutáveis. `Register` usa operação atômica de compare-and-swap: em conflito retorna `registry.identifier_conflict` e preserva integralmente a registration anterior. `Resolve` retorna exatamente uma definição ou `definition.not_found`/`definition.data_type_mismatch`. `Remove` e `Replace` são as únicas mutações explícitas. Na integração DI, registros são concluídos no startup; mutação em runtime é suportada pelo contrato, mas não é necessária ao caminho comum.

#### Validation

Validadores puros acumulam todos os erros da requisição sem executar registry, localização, assets ou renderer. A ordenação canônica é `(fieldPath ordinal, code ordinal, message ordinal)`, garantindo repetibilidade. Validações incluem identifier, data não nulo quando aplicável, cultura bem formada, output suportado, stream gravável, opções tipadas, nomes/tokens conhecidos e limites. Opções desconhecidas não são ignoradas.

#### Localization

`DictionaryLocalizationService` recebe no startup: culturas suportadas, cultura padrão, fallback e catálogos read-only. A cultura solicitada deve corresponder exatamente a uma Supported_Culture normalizada por `CultureInfo.Name`; ausência seleciona Default_Culture. As chaves são ordenadas ordinalmente e resolvidas em lote. Para cada chave: cultura selecionada → fallback (se diferente) → erro `localization.key_not_found` com chave, cultura selecionada e fallback. Cultura não suportada retorna `localization.culture_not_supported` com seu identificador. O serviço não usa cultura corrente da thread, evitando resultado ambiente-dependente.

#### Assets locais

`AssetIdentifier.TryCreate` valida 1–256 caracteres, rejeita raiz/URI, backslash, segmentos `..`, segmentos vazios ambíguos e qualquer caractere fora de `[A-Za-z0-9._/-]` antes de I/O. `FileSystemAssetProvider`:

1. associa o identificador a uma das raízes configuradas, nunca aceita caminho físico da definição;
2. combina e canonicaliza o caminho; exige contenção na raiz com comparação apropriada ao sistema operacional e separador terminal;
3. rejeita symlink/reparse point ou resolve cada target e reafirma contenção imediatamente antes da abertura;
4. abre somente para leitura e lê no máximo `MaxAssetBytes + 1`;
5. interrompe no primeiro byte excedente;
6. detecta formato por assinatura do conteúdo, não por extensão;
7. devolve `AssetContent(identifier, format, mediaType, bytes)`, sem origem física.

A política exige ao menos uma raiz local ou remoto explicitamente habilitado, ao menos um formato permitido e `MaxAssetBytes` entre 1 byte e 10 MiB.

#### Assets remotos

Remote assets ficam desabilitados por padrão. Quando habilitados, a configuração exige esquemas e hosts exatos, timeout de 1–120 s, bases remotas confiáveis e limite efetivo `min(RemoteMaxBytes, 10 MiB)`. A definição continua fornecendo apenas `AssetIdentifier`; o provider o combina com uma base previamente cadastrada, impedindo URL arbitrária.

O `HttpClient` vem de `IHttpClientFactory`, usa `ResponseHeadersRead` e redirect automático desabilitado. Em cada hop, o provider normaliza esquema/host/porta, proíbe user-info, valida allowlists antes da conexão e valida novamente todo `Location`; são aceitos no máximo cinco redirects. `Content-Length` acima do limite falha antes do body; ausência ou falsidade do header é coberta pela leitura limitada a `limite + 1`. Timeout usa linked token distinto do cancelamento do cliente. Formato é detectado por assinatura antes de entregar o asset. Logs contêm somente asset id, código estável, host sem user-info e metadados seguros; nunca body, bytes, caminho completo, credenciais, Authorization ou valores de query.

### IATec.Shared.Net.Report.QuestPdf

O assembly contém a única referência ao pacote QuestPDF. `QuestPdfReportRenderer` traduz `ResolvedReportDocument` para a DSL QuestPDF internamente; seus membros públicos usam somente contratos IATec e tipos .NET. Uma verificação de metadata cobre tipos base, interfaces, assinaturas, genéricos, constraints, atributos, eventos, delegates, fields e properties dos outros assemblies.

#### Shared layout

`StandardReportDocument` compõe em toda página:

- **cabeçalho:** área fixa com logo autorizado à esquerda, título central e slot tipado opcional de informação à direita;
- **corpo:** conteúdo da definição com margens seguras e sem sobrepor header/footer;
- **rodapé:** faixa visual, texto localizado de geração/instituição e `página/total`;
- **paginação:** número corrente e total fornecidos pelo mecanismo.

Essa estrutura migra o comportamento observável de `default.blade.php`/`default.css`, sem copiar seu HTML/CSS. Header, footer e tema são componentes reutilizáveis e idempotentes por página. Testes estruturais asseguram sua repetição em documentos multipágina.

#### Componentes e temas

`Components` contém tradutores internos para texto, tabelas, imagens, stacks e page breaks, além de componentes públicos seguros como `StandardHeaderOptions` e `StandardFooterOptions`. `Themes` expõe configuração tipada, sem objetos QuestPDF:

```csharp
public sealed record QuestPdfThemeOptions(
    FontFamilyToken PrimaryFont,
    TypographyScale Typography,
    ReportColorPalette Colors,
    ReportSpacingScale Spacing,
    BorderScale Borders);

public sealed record QuestPdfAdapterOptions(
    QuestPdfLicenseKind License,
    ThemeIdentifier DefaultTheme,
    LayoutIdentifier DefaultLayout,
    IReadOnlyDictionary<ThemeIdentifier, QuestPdfThemeOptions> Themes);
```

Cores são valores RGB/ARGB validados; escalas têm limites numéricos; fontes são aliases registrados, nunca path livre. `ReportRenderOptions` seleciona IDs conhecidos, page size/orientation e opções fechadas. Alterar tema ou layout não altera a `IReportDefinition`.

#### Licença e falhas

`QuestPdfLicenseKind` suporta apenas modalidades reconhecidas pelo adapter (inicialmente Community, Professional e Enterprise). Não há default. `ValidateOnStart` rejeita ausência/valor desconhecido com `questpdf.license.required` ou `questpdf.license.unsupported`. A biblioteca configura QuestPDF uma vez no startup. Falhas conhecidas do mecanismo viram `rendering.failed`; mensagem e detalhes públicos omitem nomes de tipos/namespaces QuestPDF. O log interno pode manter exception completa sob controle do host, mas o envelope público permanece sanitizado.

### IATec.Shared.Net.Report.AspNetCore

#### DependencyInjection

```csharp
public static class ReportServiceCollectionExtensions
{
    public static ReportLibraryBuilder AddIATecReports(
        this IServiceCollection services,
        Action<ReportLibraryOptions> configure);
}

public sealed class ReportLibraryBuilder
{
    public ReportLibraryBuilder AddDefinition<TData>(
        ReportIdentifier id,
        IReportDefinition<TData> definition);

    public ReportLibraryBuilder UseRenderer<TRenderer>()
        where TRenderer : class, IReportRenderer;
}
```

O AspNetCore package registra pipeline, registry, localization e asset provider; `UseRenderer<TRenderer>` registra uma porta genérica sem conhecer QuestPDF. O adapter oferece `UseQuestPdf(...)` em seu próprio namespace, sobre o mesmo builder. Um hosted startup validator usa `ValidateOnStart`, conta descriptors resolvíveis de `IReportRenderer` e exige exatamente um. Também valida licença QuestPDF quando o adapter está presente, culturas/default/fallback e Asset_Policy. Erros listam o nome lógico da opção, nunca segredo.

Lifetimes: registry/catálogos/policies/renderer são singleton após validação; pipeline é transient ou scoped sem estado; `HttpClient` vem da factory; nenhuma definição captura serviço scoped.

#### HTTP results

`ReportHttpResults.From(request)` ou `ReportResult.ToHttpResult()` produz um `IResult` dedicado:

| Condição antes de `HasStarted` | Status | Corpo/cabeçalhos |
|---|---:|---|
| sucesso bytes | 200 | `application/pdf`, `Content-Disposition` seguro com filename |
| sucesso stream | 200 | `application/pdf`; corpo escrito diretamente |
| Validation | 400 | Problem Details com códigos estáveis |
| Definition `not_found` | 404 | Problem Details |
| Asset rejeitado | 422 | Problem Details sanitizado |
| Rendering/erro interno | 500 | Problem Details com código estável |
| cancelamento | sem sucesso | encerra sem criar resultado bem-sucedido |

Nomes de arquivo passam por normalização de `Content-Disposition` e rejeitam CR/LF. Para bytes, a geração termina antes de iniciar a resposta. Para stream, headers são definidos antes da renderização; se ocorrer falha após `HasStarted`, o resultado aborta a conexão/resposta e registra código interno, sem trocar status nem escrever envelope de sucesso. `HttpContext.RequestAborted` é exatamente o token passado ao pipeline.

## Data Models

### Modelo de domínio e invariantes

```mermaid
classDiagram
    class ReportRequest~TData~ {
      +ReportIdentifier ReportId
      +TData Data
      +CultureInfo? Culture
      +ReportOutputTarget Output
      +ReportRenderOptions Options
    }
    class ReportDocument {
      +DocumentMetadata Metadata
      +ReportBlock[] Body
      +LocalizationKey[] LocalizationKeys
      +AssetIdentifier[] AssetIdentifiers
    }
    class ResolvedReportDocument {
      +ResolvedMetadata Metadata
      +ResolvedBlock[] Body
      +ResolvedAsset[] Assets
      +ResolvedRenderOptions Options
    }
    class ReportResult
    class ReportSuccess
    class ReportFailure
    class PipelineStageError {
      +PipelineStage Stage
      +string Code
      +string Message
      +ErrorDetail[] Details
    }
    ReportRequest~TData~ --> ReportDocument : definition creates
    ReportDocument --> ResolvedReportDocument : localization + assets
    ReportResult <|-- ReportSuccess
    ReportResult <|-- ReportFailure
    ReportFailure *-- PipelineStageError
```

| Modelo | Invariantes |
|---|---|
| `ReportIdentifier` | 1–128 caracteres; valor preservado; comparação ordinal |
| `AssetIdentifier` | 1–256; relativo; alfabeto permitido; nenhum segmento `..`; sem origem física/remota |
| `LocalizationKey` | não vazia, limite documentado, comparação ordinal |
| `ReportRenderOptions` | apenas enums, IDs e value objects validados; sem CSS/raw renderer options |
| `ReportDocument` | body e referências não nulos; ordem dos blocks preservada; referências distintas coletadas deterministicamente |
| `ResolvedReportDocument` | nenhuma chave/asset pendente; conteúdo de asset dentro da policy; apropriado para renderização sem I/O adicional |
| `AssetContent` | bytes, formato detectado e media type coerentes; tamanho dentro do limite |
| `PipelineStageError` | stage e code estáveis; mensagem pública sanitizada; detalhes permitidos em allowlist |
| `ReportSuccess` | filename não vazio, media type exatamente `application/pdf`, variante de conteúdo igual ao output solicitado |

### Opções e políticas

```csharp
public sealed record AssetPolicyOptions(
    IReadOnlyList<LocalAssetRoot> LocalRoots,
    IReadOnlySet<AssetFormat> AllowedFormats,
    long MaxAssetBytes,
    RemoteAssetPolicyOptions Remote);

public sealed record RemoteAssetPolicyOptions(
    bool Enabled,
    IReadOnlySet<string> AllowedSchemes,
    IReadOnlySet<string> AllowedHosts,
    TimeSpan Timeout,
    long MaxDownloadBytes,
    IReadOnlyList<RemoteAssetBase> Bases);

public sealed record ReportRenderOptions(
    LayoutIdentifier Layout,
    ThemeIdentifier Theme,
    PageSize PageSize,
    PageOrientation Orientation,
    DocumentMetadataOptions Metadata);
```

Configurações são validadas no startup e copiadas para snapshots imutáveis. `Remote=false` ignora e não inicializa transporte remoto; `Remote=true` exige todas as listas/limites. Valores secretos não fazem parte dessas options.

### Taxonomia de erro

| Stage | Códigos exemplares | Dados públicos permitidos |
|---|---|---|
| Validation | `request.required`, `request.output.unsupported`, `stream.not_writable` | field path e limite seguro |
| Definition | `definition.not_found`, `definition.data_type_mismatch`, `definition.failed` | report id e tipo esperado em nome lógico |
| Localization | `localization.culture_not_supported`, `localization.key_not_found` | cultura, fallback e chave |
| Assets | `asset.identifier.invalid`, `asset.outside_root`, `asset.format_not_allowed`, `asset.too_large`, `asset.redirect_not_allowed`, `asset.redirect_limit`, `asset.timeout` | asset id, formato/limite; nunca origem completa/query |
| Rendering | `rendering.failed`, `stream.write_failed` | código e correlation id; nunca tipo QuestPDF |

A tabela de códigos é parte da documentação de API. Novos códigos compatíveis podem ser adicionados em MINOR; remoção ou mudança semântica exige MAJOR.

## Baseline de Engenharia e Política Stable-Only

### Bootstrap reproduzível

`global.json` é a fonte única da versão do SDK e contém uma versão completa da linha 10, escolhida no Bootstrap (por exemplo, `10.0.1xx`, nunca um prefixo), com bloqueio de resolução:

```json
{
  "sdk": {
    "version": "10.0.<patch-exato-selecionado>",
    "rollForward": "disable",
    "allowPrerelease": false
  }
}
```

O placeholder acima representa o valor decidido no Bootstrap; o arquivo implementado conterá somente a versão numérica real. O gate `stable-policy` exige major 10, SemVer completo, `rollForward=disable`, `allowPrerelease=false` e ausência de sufixo pré-release. Ele roda por script versionado antes de restore, build ou execução de tool.

Todas as ferramentas locais necessárias à CI — incluindo DocFX e analisadores executáveis — ficam em `.config/dotnet-tools.json`, cada uma com `version` exata. A solution não depende de tools globais da máquina. `dotnet tool restore` ocorre somente depois de o gate validar o manifesto; `dotnet format` é o comando fornecido pelo SDK já fixado em `global.json`, portanto sua versão acompanha exatamente o SDK. O gate rejeita wildcard, range, variável MSBuild, canal ou alias dinâmico em SDK, `PackageVersion`, `GlobalPackageReference` e tool manifest.

### Seleção e congelamento de dependências

`eng/scripts/select-stable-version` implementa a seleção em duas fases, separada do build de release. Para packages e Dotnet_Tools, o script consulta os feeds configurados em `NuGet.config` e aplica o mesmo algoritmo ao package ID da tool; para SDK, consulta o índice oficial/configurado de releases .NET, restringe à major 10 e exige canal classificado como estável. O seletor recebe explicitamente `sdk`, `nuget-package` ou `dotnet-tool`, de modo que nenhum componente usa descoberta implícita do CLI:

1. consulta as fontes aplicáveis, registra URL lógica, timestamp UTC e hash do índice/resposta, normaliza versões por SemVer e elimina unlisted, deprecated quando proibida pela policy, versões que a fonte marque como não estáveis e qualquer versão com pre-release;
2. ordena os candidatos estáveis por SemVer decrescente e avalia cada candidato, do maior para o menor, em worktree descartável;
3. grava o candidato como versão exata em `Directory.Packages.props`, força uma única regeneração controlada dos `packages.lock.json` somente nessa worktree de seleção e examina todo o grafo direto/transitivo;
4. antes do restore de validação, executa `stable-policy` sobre CPM, tool manifest e lockfiles gerados; depois executa restore locked, build Release, testes obrigatórios, Analyzer_Set, `dotnet format --verify-no-changes --no-restore` e API compatibility;
5. seleciona o primeiro candidato que passa por todos os gates — portanto a maior Stable_Version disponível e compatível na data registrada. Se nenhum candidato passar, não altera versões nem lockfiles vigentes e retorna falha identificável; jamais tenta uma pre-release como fallback.

A descoberta transitiva inicial é uma operação isolada e não publicável. No Update_Pull_Request e na Release_Pipeline, os lockfiles já estão versionados: `stable-policy` examina todas as bibliotecas diretas de `Directory.Packages.props` e todos os nós transitivos de cada `packages.lock.json` **antes** de `dotnet restore --locked-mode`. Restore com `--force-evaluate`, lockfile ausente/alterado ou resolução diferente é proibido fora do seletor. CPM contém somente versões exatas para restore/build; ranges existem exclusivamente na transformação controlada do nuspec descrita em Empacotamento e nunca são usados para resolver o workspace.

O classificador `StableVersionPolicy` é case-insensitive e rejeita: qualquer SemVer com componente pré-release; identificadores contendo `preview`, `alpha`, `beta`, `rc`, `nightly`, `canary`, `dev` ou designação equivalente cadastrada; e qualquer versão que a fonte marque como não estável, mesmo sem um marcador textual conhecido. Também rejeita `*`, intervalos, propriedades indeterminadas e aliases de canal. O parser devolve componente, origem, versão e razão sem incluir credenciais da fonte.

### Contrato do Update Pull Request e implantação

Todo Planned_Update inclui `eng/update-evidence/<update-id>.json`, validado por schema, com: componente; versão atual e proposta; data/hora UTC da seleção; fontes consultadas; candidatos estáveis avaliados; razão de compatibilidade/rejeição; hashes de `Directory.Packages.props`, tool manifest e lockfiles; SHA do commit; comandos versionados; IDs/URLs dos runs; e resultado individual de restore locked, Release build, tests, analyzers, format e API compatibility. O corpo do Update_Pull_Request referencia esse artifact. Evidência ausente, divergente do SHA ou produzida antes da versão/lockfiles finais bloqueia integração.

A pipeline de update apenas valida e integra metadados/version pins; ela não possui credencial nem job de produção. Após merge, um estágio/pipeline de deployment separado consome exatamente o commit e artifacts aprovados, usa Azure Environment protegido e exige aprovação manual explícita. A aprovação é registrada com identidade, timestamp e artifact hashes. Ausência/rejeição/expiração da aprovação impede deployment sem invalidar o pacote já verificado.

### Baseline estática e formatação

Um `.editorconfig` raiz versiona charset, final de linha, indentação, ordenação de `using`, convenções C# e severidades de analyzer. `Directory.Build.props` aplica aos seis projetos `TargetFramework=net10.0`, `Nullable=enable`, geração de XML, `TreatWarningsAsErrors=true`, `AnalysisMode=AllEnabledByDefault` e o mesmo Analyzer_Set; versões dos analyzers são exatas no CPM e seus assets são privados ao build. Um architecture test avalia as propriedades MSBuild efetivas de cada projeto e compara os IDs/versões/hashes dos analyzers, impedindo override local divergente.

Não existem exclusões globais: o gate rejeita `NoWarn`, `WarningsNotAsErrors`, `nowarn` de linha de comando, severidade global `none/silent` para diagnostics do compilador/Analyzer_Set e supressões compartilhadas sem decisão específica. Os diagnostics de APIs com `[Obsolete]` (`CS0612`/`CS0618`) tornam-se erros. Para APIs oficialmente obsoletas que não carreguem atributo, `Microsoft.CodeAnalysis.BannedApiAnalyzers` usa um `BannedSymbols.txt` versionado, atualizado pelo Planned_Update da tecnologia. Fixtures mutantes provam que cada API banida falha; não há baseline de warnings tolerados.

Após restore locked e antes de build/pack, a CI executa `dotnet format --verify-no-changes --no-restore`; qualquer diferença falha. O build Release roda analyzers durante compilação, e nenhum estágio usa flags para desabilitá-los. O subconjunto automatizável de SOLID fica em `eng/architecture-rules.json`: allowlist e ausência de ciclos entre projetos, dependência de abstrações nas fronteiras, proibição de service locator, ausência de referências de adapter no Core, vazamento de implementação na Public_API e limites versionados de acoplamento/complexidade/cohesão suportados pelo Analyzer_Set. O gate não afirma provar aspectos subjetivos de SOLID; ele exige integralmente todas as regras objetivas catalogadas.

### Fronteiras assíncronas, cancelamento e defaults seguros

Um teste de metadata mantém catálogo versionado das operações da Public_API que realizam I/O, espera ou enumeram fonte assíncrona. Cada uma deve usar sufixo `Async`, retornar `Task`, `ValueTask` ou `IAsyncEnumerable<T>` adequado e receber `CancellationToken` como último parâmetro; uma alternativa síncrona bloqueante pública é proibida. Testes com spies verificam que exatamente o token recebido atravessa pipeline, localization, assets, HTTP e renderer. Loops de leitura observam o token entre chunks, `OperationCanceledException` não vira `ReportResult.Success` e adapters de terceiros documentam a obrigação cooperativa.

A factory de opções produz invariavelmente estes Secure_Defaults antes de overrides explícitos: Remote_Assets desabilitados, `MaxAssetBytes=10 MiB`, timeout remoto de 30 segundos, no máximo cinco redirects e comportamento fail-closed. Overrides ainda respeitam os limites dos requisitos. Toda decisão de segurança valida **todas** as entradas influentes antes do primeiro filesystem open, DNS/HTTP send, leitura de body ou renderer; testes adversariais combinam admissão válida com id/root/base/redirect divergente e exigem zero I/O no efeito protegido.

O verificador `change-completeness` calcula o impacto a partir do diff e do mapa símbolo/path. Qualquer alteração de comportamento observável, Public_API, configuração ou procedimento de update deve incluir na mesma mudança: teste automatizado do comportamento novo/alterado e atualização de **todos** os artefatos afetados entre XML_Documentation, Package_README, API_Reference e Samples. Ele rejeita teste sem vínculo ao requirement/property, documentação parcial, baseline removido/afrouxado e mudança classificada manualmente como “interna” quando o diff expõe impacto.

## Correctness Properties

*Uma propriedade é uma característica ou comportamento que deve permanecer verdadeiro em todas as execuções válidas de um sistema — isto é, uma afirmação formal sobre o que o sistema deve fazer. As propriedades conectam especificações legíveis por pessoas a garantias de correção verificáveis por máquina.*

A reflexão eliminou propriedades duplicadas: ordem e curto-circuito são uma única garantia; bytes e stream são comparados por uma propriedade metamórfica; limites pontuais entram nos generators das propriedades gerais; classificação de impacto, bump e publicação continuam separadas porque uma não implica a outra. Para o Requirement 15, seleção stable-only, persistência exata, ausência de floating e fallback sem pre-release formam uma única política; async/signature/propagação de token formam uma fronteira cancelável; nullable/analyzers/formatação/warnings/Obsolete/SOLID automatizável formam um baseline de engenharia. Critérios estritamente operacionais de lockfile, evidência e aprovação permanecem em testes de integração/smoke em vez de propriedades artificiais.

### Property 1: Grafo de projetos permitido e acíclico

Para todo grafo de referências formado pelos seis projetos, a verificação de arquitetura aceita o grafo se, e somente se, ele é acíclico e todas as arestas pertencem à allowlist definida; qualquer ciclo ou aresta adicional é rejeitado.

**Validates: Requirements 1.12, 1.13, 1.14, 1.15, 1.16, 1.17, 1.18, 1.19, 15.24**

### Property 2: Pureza recursiva da API pública

Para todo tipo ou membro público fora de `IATec.Shared.Net.Report.QuestPdf`, incluindo bases, interfaces, assinaturas, genéricos, constraints, atributos, delegates, eventos, fields e properties, todo tipo alcançável em sua metadata pertence à allowlist do respectivo assembly e nenhum pertence a QuestPDF.

**Validates: Requirements 2.2, 2.3, 2.4, 2.6, 2.7, 2.8, 4.3**

### Property 3: Renderer substituível

Para todo `ResolvedReportDocument` válido e todo renderer alternativo determinístico, executar o pipeline sem o assembly QuestPDF produz exatamente o resultado definido por esse renderer.

**Validates: Requirements 2.9, 2.10**

### Property 4: Ordem e curto-circuito do pipeline

Para toda requisição e para toda etapa configurada para falhar, o trace observado é um prefixo de `Validation, Definition, Localization, Assets, Rendering`, sem repetição, e nenhuma etapa posterior à primeira falha é iniciada.

**Validates: Requirements 3.2, 3.3, 3.4, 3.5, 3.6, 3.14**

### Property 5: Cardinalidade de definição e resultado

Para toda requisição válida cujo identificador possui uma registration compatível, o pipeline resolve exatamente uma definição e, se o renderer conclui, retorna exatamente um `ReportResult.Success`.

**Validates: Requirements 3.7, 3.8**

### Property 6: Validação completa, estável e sem efeitos

Para toda combinação de campos obrigatórios ou opções inválidas, o pipeline retorna exatamente o conjunto ordenado de erros previsto pelo modelo, produz o mesmo conjunto em repetições e não chama registry, localização, assets ou renderer.

**Validates: Requirements 3.9, 6.8, 6.9, 6.16, 12.9**

### Property 7: Invariantes de sucesso

Para toda geração bem-sucedida, o resultado contém media type `application/pdf`, filename não vazio e a variante de conteúdo correspondente ao output solicitado.

**Validates: Requirements 3.15, 3.16, 3.17**

### Property 8: Repetição consistente de layout e tema

Para todo documento de duas ou mais páginas e toda repetição de um componente sob o mesmo tema, cada página conserva a estrutura de header/body/footer/paginação e cada ocorrência conserva tipografia, cor e espaçamento.

**Validates: Requirements 4.5, 4.6, 4.7**

### Property 9: Tema independente da definição

Para toda definição e para quaisquer dois temas válidos, trocar tipografia, paleta ou espaçamento altera somente atributos visuais resolvidos, sem modificar a definição nem seu conteúdo lógico.

**Validates: Requirements 4.8, 4.9, 4.10**

### Property 10: Sanitização do adapter

Para toda falha produzida dentro do adapter, o erro público correspondente não contém nome de assembly, namespace nem tipo QuestPDF.

**Validates: Requirements 4.14, 4.15**

### Property 11: Completude e equivalência dos transportes

Para todo documento válido, bytes e stream gerados com a mesma requisição/configuração são PDFs completos e reconhecíveis e, após normalizar metadata não lógica, possuem o mesmo texto, assets, ordem, páginas e propriedades visuais observáveis.

**Validates: Requirements 5.1, 5.2, 5.3, 5.4, 5.7, 12.8**

### Property 12: Posição e prefixo de stream

Para todo stream gravável com qualquer prefixo e posição inicial válida, a geração começa nessa posição e preserva byte a byte todo o prefixo anterior.

**Validates: Requirements 5.5, 5.6**

### Property 13: Ownership do stream

Para todo stream fornecido pelo consumidor, em sucesso ou falha, o pipeline não executa seek, flush final, dispose ou close e o stream permanece aberto.

**Validates: Requirements 5.10, 5.11, 5.12**

### Property 14: Máquina de estados do Registry

Para toda sequência de register/resolve/remove/replace com identifiers de 1 a 128 caracteres, o estado observado equivale a um mapa ordinal: conflitos não alteram associação existente e somente remove/replace explícitos a modificam.

**Validates: Requirements 6.1, 6.4, 6.5, 6.6, 6.7, 12.3**

### Property 15: Resolução de localização determinística

Para todo catálogo, cultura suportada opcional e conjunto de chaves, cada chave resolve na cultura selecionada ou no fallback; se ausente em ambos, o erro contém chave, cultura e fallback; repetições produzem texto ou erro idêntico.

**Validates: Requirements 6.10, 6.11, 6.12, 6.13, 6.14, 6.15, 6.17, 12.4**

### Property 16: Limites da Asset Policy

Para toda configuração de assets, ela é válida se, e somente se, possui origem local ou remoto habilitado, ao menos um formato, tamanho local entre 1 byte e 10 MiB e, quando remota, allowlists não vazias e timeout entre 1 e 120 segundos.

**Validates: Requirements 7.1, 7.2, 7.3, 7.17, 7.18, 7.19**

### Property 17: Gramática de AssetIdentifier

Para toda string, `AssetIdentifier.TryCreate` aceita se, e somente se, o comprimento está entre 1 e 256, a referência é relativa, todos os caracteres pertencem ao alfabeto permitido e nenhum segmento é `..`.

**Validates: Requirements 7.4, 7.5**

### Property 18: Identificador hostil causa zero I/O

Para todo identificador absoluto, contendo `..` ou caractere proibido, a resolução falha antes de qualquer acesso a filesystem, DNS, HTTP ou renderer.

**Validates: Requirements 7.6, 7.7, 7.8, 12.10**

### Property 19: Leitura local confinada e limitada

Para todo asset local, somente arquivos cujo destino canonicalizado permanece em uma raiz autorizada são lidos; a leitura consome no máximo `limite + 1` bytes e só entrega conteúdo cuja assinatura corresponde a formato permitido.

**Validates: Requirements 7.9, 7.10, 7.11, 7.12**

### Property 20: Falhas e diagnostics não vazam dados

Para toda falha contendo canários em bytes, paths, credenciais, Authorization ou query values, nenhum canário aparece no erro público, log sanitizado ou Diagnostic_Artifact retido.

**Validates: Requirements 7.13, 7.14, 7.15, 14.24**

### Property 21: Política remota fail-closed por hop

Para toda cadeia de redirects e resposta chunked, cada destino é validado antes do acesso, destinos não autorizados jamais são chamados, no máximo cinco redirects são seguidos e a leitura para no primeiro byte além de `min(RemoteMaxBytes, 10 MiB)`.

**Validates: Requirements 7.20, 7.21, 7.22, 7.23, 7.25**

### Property 22: Cardinalidade e completude do startup

Para toda configuração de DI, o startup é aceito se, e somente se, há exatamente um renderer e todas as opções obrigatórias são válidas; toda configuração rejeitada identifica cada opção inválida.

**Validates: Requirements 8.2, 8.3, 8.4, 8.5, 8.6**

### Property 23: Content-Disposition seguro

Para todo filename válido, o HTTP result produz um `Content-Disposition` semanticamente equivalente; para todo filename com CR/LF ou sintaxe perigosa, ele rejeita ou normaliza sem permitir injeção de cabeçalho.

**Validates: Requirements 8.9**

### Property 24: Propagação de cancelamento HTTP

Para todo request HTTP cancelado em qualquer etapa, o token observado pelo pipeline é o `RequestAborted` daquela requisição e nenhum `ReportResult.Success` é produzido.

**Validates: Requirements 8.16, 8.17, 12.16**

### Property 25: Cobertura da XML Documentation

Para todo tipo e membro público, a documentação XML contém summary; todo parâmetro e retorno aplicável está descrito; toda operação com `CancellationToken` documenta cancelamento.

**Validates: Requirements 9.1, 9.2, 9.3, 9.4, 9.5, 9.6**

### Property 26: Versão coerente da referência de API

Para todo pacote produzido numa release, a referência de API correspondente é gerada do XML do mesmo assembly e exibe exatamente a versão do package manifest.

**Validates: Requirements 9.13, 9.14**

### Property 27: Gramática de Conventional Commit

Para toda mensagem de commit avaliada, ela é aceita se, e somente se, possui tipo permitido, escopo não vazio e permitido, descrição não vazia e, quando breaking, `!` ou footer `BREAKING CHANGE:`.

**Validates: Requirements 10.11, 10.12, 10.13, 10.14, 10.15**

### Property 28: Classificação SemVer exata por pacote

Para todo conjunto de mudanças desde a última release de cada pacote, o impacto calculado é o máximo entre diff de API, tipo de commit, mudança de dependência/conteúdo e decisão documentada; major/minor/patch afeta somente pacotes pertinentes, e bump menor ou maior sem decisão é rejeitado.

**Validates: Requirements 2.11, 2.12, 2.13, 10.5, 10.6, 10.7, 10.16, 10.17, 10.18, 12.14, 12.15**

### Property 29: Bijeção e isolamento dos changelogs

Para todo histórico avaliado, cada commit pertinente aparece uma vez no changelog de cada pacote afetado e em nenhum não afetado; toda entrada aponta para commit existente, versão/data/categoria válidas e breaking entry possui migração.

**Validates: Requirements 11.5, 11.6, 11.7, 11.8, 11.9, 11.10, 11.11, 11.12, 11.13, 11.14, 11.15**

### Property 30: Coerência de licença e avisos

Para todo grafo restaurado, o inventário contém cada dependência direta/transitiva, toda licença pertence à policy ou possui decisão explícita, avisos obrigatórios estão presentes e nenhum aviso é órfão; todos os manifests usam `MIT`.

**Validates: Requirements 13.3, 13.7, 13.8, 13.9, 13.10, 13.11, 13.12, 13.13, 13.14**

### Property 31: Integridade do package manifest

Para todo pacote publicável, ranges internos/externos têm limite inferior inclusivo validado e superior exclusivo na próxima major, metadados obrigatórios estão presentes, e nupkg/snupkg contêm documentação, símbolos e origem da mesma versão.

**Validates: Requirements 14.5, 14.6, 14.7, 14.8, 14.9, 14.10, 14.11, 14.12**

### Property 32: Publicação seletiva

Para todo diff desde as tags independentes, o conjunto de packages criado, inspecionado e enviado é exatamente o fixed point dos pacotes pertinentes calculado pelo mapa de paths e pelas mudanças necessárias em seus manifests; nenhum pacote fora desse conjunto é enviado.

**Validates: Requirements 14.17, 14.21**

### Property 33: Baseline de plataforma coerente

Para toda configuração candidata da solution e para toda linha inicial da matriz de compatibilidade, a validação aceita a baseline se, e somente se, os seis projetos declaram exclusivamente `net10.0`, o AspNetCore_Package contém exatamente uma `FrameworkReference` para `Microsoft.AspNetCore.App`, a versão mínima registrada do .NET é 10 e a faixa inicial registrada do ASP.NET Core é `[10.0.0,11.0.0)`.

**Validates: Requirements 1.22, 1.23, 10.19, 10.20**

### Property 34: Política stable-only, exata e monotônica

Para todo catálogo de versões de SDK, pacote ou tool e todo estado vigente, a seleção escolhe a maior versão estável que passa por todos os gates, persiste-a como versão exata e sem floating; classifica como pré-release qualquer versão com sufixo SemVer, marcador `preview|alpha|beta|rc|nightly|canary|dev` em qualquer casing ou sinalização não estável da fonte; e, se não existir candidata estável compatível, rejeita a atualização sem modificar versões ou lockfiles vigentes.

**Validates: Requirements 15.1, 15.2, 15.4, 15.8, 15.9, 15.10, 15.11, 15.12, 15.29**

### Property 35: Compatibilidade exige todos os gates

Para toda candidata estável e toda combinação de resultados de restore locked, build Release, testes obrigatórios, Analyzer_Set, Code_Formatting e API compatibility, a candidata é classificada como compatível se, e somente se, todos os resultados são sucesso para a mesma versão, mesmo commit e mesmos lockfiles.

**Validates: Requirements 15.3, 15.14**

### Property 36: Fronteira pública assíncrona e cancelável

Para toda operação da Public_API classificada como I/O ou espera, sua assinatura é assíncrona e aceita `CancellationToken`; para toda cadeia de Cancellable_Operations, cada chamada descendente recebe exatamente o token da borda e um token cancelado impede a produção de sucesso.

**Validates: Requirements 15.21, 15.22, 15.23**

### Property 37: Baseline de engenharia uniforme

Para todo um dos seis projetos e toda fixture inspecionada, a validação aceita o código se, e somente se, `Nullable` está habilitado, o Analyzer_Set efetivo é idêntico e versionado, não há divergência de `dotnet format`, warning do compilador/analyzer, exclusão global, uso de Obsolete_API nem violação de regra SOLID automatizável catalogada.

**Validates: Requirements 15.16, 15.17, 15.18, 15.19, 15.20, 15.25**

### Property 38: Secure defaults e falha antes do efeito

Para toda configuração inicial sem override, Remote_Assets permanece desabilitado, o limite por asset é 10 MiB, o timeout remoto é 30 segundos e o limite é cinco redirects; para toda combinação em que uma validação de segurança falha, nenhum filesystem, DNS, HTTP, leitura de conteúdo ou renderer protegido é acessado depois da falha.

**Validates: Requirements 15.26, 15.27**

### Property 39: Atomicidade entre mudança, teste e documentação

Para todo diff que altera comportamento observável, Public_API, configuração ou procedimento de update, `change-completeness` aceita a mudança se, e somente se, o mesmo diff contém testes vinculados ao comportamento e atualiza todos os artefatos XML_Documentation, Package_README, API_Reference e Samples afetados pelo mapa de impacto.

**Validates: Requirements 15.28**

## Error Handling

### Princípios

1. **Fail closed:** entrada inválida, config incompleta, origem não autorizada, erro de dependência ou estado inesperado encerra o fluxo antes do efeito seguinte.
2. **Erro como dado:** falhas esperadas retornam `ReportResult.Failure` com códigos estáveis; exceções não são parte do contrato normal.
3. **Sanitização por allowlist:** apenas fields explicitamente permitidos entram em erro, log e Problem Details.
4. **Agregação controlada:** validação retorna todos os erros; etapas posteriores retornam um erro primário e causas seguras, sem continuar.
5. **Observabilidade separada:** resposta pública recebe código/correlation id; logging interno estruturado recebe stage, duração e exception, sujeito ao redactor.
6. **Sem rollback enganoso em stream:** após escrita parcial, o pipeline informa falha e mantém o stream aberto, mas não promete restaurar seu conteúdo.

### Matriz de falhas

| Origem | Código/Stage | Efeito | Próxima etapa | HTTP antes de iniciar |
|---|---|---|---|---:|
| request/options/stream | Validation | agrega erros ordenados | não executa | 400 |
| id não registrado/tipo divergente | Definition | failure único | não executa | 404 para not found; 400 para tipo inválido |
| cultura/chave | Localization | failure com ids seguros | não executa | 422 por contrato de domínio |
| asset id/origem/formato/tamanho/redirect | Assets | failure sanitizado | renderer não executa | 422 |
| timeout de asset | Assets | distingue timeout interno de cancelamento cliente | renderer não executa | 422/504 conforme policy HTTP documentada; padrão 422 |
| QuestPDF/output stream | Rendering | failure sanitizado | termina | 500 |
| cancelamento cliente | cancelamento propagado | nenhum success | termina em até 5 s após observação | resposta encerrada sem sucesso |
| falha após `HasStarted` | transporte | log + abort | termina | status não pode ser reescrito |

`OperationCanceledException` somente é reconhecida como cancelamento do cliente quando o token correspondente está solicitado. Timeout remoto usa código `asset.timeout`; não é confundido com `RequestAborted`. O pipeline checa cancelamento antes/depois de cada stage e todas as implementações próprias cooperam durante loops de leitura/renderização. O teste temporal usa limite de 5 segundos; a biblioteca não consegue garantir esse prazo para implementações terceiras que ignorem o token, fato documentado no contrato do renderer/provider.

### Segurança de logs e erros

Um `IReportErrorRedactor` interno recebe estruturas tipadas, nunca strings de exception concatenadas. Chaves permitidas incluem `reportId`, `assetId`, `culture`, `stage`, `code`, `limit` e correlation id. Chaves proibidas incluem conteúdo, path completo, URI completa, query, headers, credenciais, stack trace público e dados da requisição. Diagnostic artifacts passam por varredura de padrões e canários antes da publicação; falha da varredura impede retenção/publicação do artifact inseguro e mantém apenas um registro mínimo seguro.

## Testing Strategy

### Abordagem e projetos

`IATec.Shared.Net.Report.Tests.NetCore` usa xUnit e **FsCheck** (via integração xUnit) com versões exatas centralizadas. Unit tests cobrem exemplos, limites e falhas; property tests cobrem lógica universal; integration tests cobrem filesystem, HTTP, DI, QuestPDF, packages, processo isolado e governança de updates. Testes visuais/estruturais validam PDFs. Ferramentas e versões ficam fixas no tool manifest e em `Directory.Packages.props`; `global.json`, CPM, tool manifest e lockfiles passam pelo gate stable-only antes de qualquer execução.

Cada property test executa no mínimo 100 casos (padrão: 200; CI noturna: 1.000), suporta seed reproduzível e implementa exatamente uma propriedade deste documento. As Properties 34–39 usam generators de catálogos SemVer, grafos transitivos, combinações de gates, metadata pública, configurações e diffs; chamadas reais a feeds, CLI e Azure Pipelines ficam em smoke/integration tests. Cada teste contém comentário:

```text
Feature: iatec-report-library, Property {N}: {título da propriedade}
```

Generators produzem value objects válidos por construção e shrinkers preservam a classe do ataque (por exemplo, traversal continua contendo `..`). I/O é substituído por streams/handlers instrumentados em PBT; serviços reais são reservados a integration tests.

### Suites automatizadas

| Suite | Escopo | Técnica |
|---|---|---|
| Unit | validators, identifiers, registry, fallback, errors, stream wrapper, release classifier | xUnit examples/theories |
| Property | Properties 1–39 | FsCheck, mínimo 100 iterações |
| Architecture | grafo/ciclos, áreas, referências, API allowlists, fronteiras async e regras SOLID automatizáveis | MSBuild XML + reflection/metadata load context + fixtures mutantes |
| Renderer | árvore lógica → PDF, layouts, temas, falhas | QuestPDF real em ambiente fixo |
| Assets local | containment, symlink, tamanho, assinatura | temp filesystem em Linux e Windows |
| Assets remote | redirects, timeout, chunks, allowlists | `HttpMessageHandler` determinístico; servidor loopback para integração |
| ASP.NET Core | DI/startup/status/headers/cancelamento/stream abort | `WebApplicationFactory`/TestServer |
| Isolation | Abstractions/Core + renderer alternativo sem QuestPDF | processo temporário com probing path controlado |
| API compatibility | pacote candidato versus última versão estável | Package Validation/API compatibility do SDK + fixtures mutantes |
| Packaging | nuspec, ranges, README/XML/changelog/PDB/Source Link | inspeção zip e metadata |
| Release logic | commits, paths, SemVer, changelog, affected set | repositórios Git temporários gerados |
| Stable policy | SDK/NuGet/tools exatos, classificação pre-release, floating e grafo transitivo | property tests do parser/seletor + manifests/lockfiles mutantes |
| Engineering baseline | `.editorconfig`, nullable, analyzer parity, warnings, Obsolete, format e change completeness | MSBuild evaluation + Roslyn fixtures + `dotnet format --verify-no-changes` |
| Update governance | evidência do PR, hashes, mesmos inputs e deployment manual separado | schema/fixture tests + dry-run de Azure Pipeline sem credencial de produção |
| License | inventário, SPDX, notices | restore graph + policy validator |
| Samples | bytes, stream, layout/theme, fallback, asset e endpoint | execução Release automatizada |

### Casos example/edge obrigatórios

- identifiers com 0/1/128/129 e assets com 0/1/256/257 caracteres;
- stream read-only; stream que falha antes e depois do primeiro write; stream seekable e non-seekable;
- erro em cada stage e prova de zero chamadas posteriores;
- licença QuestPDF ausente e valor de binding desconhecido;
- culturas default, suportada, desconhecida, chave apenas no fallback e ausente em ambos;
- paths absolutos Windows/Unix, encoded traversal, separadores, symlink/reparse point e case sensitivity;
- Content-Length falso/ausente, chunks acima do limite, redirects 5/6, troca de host/esquema/porta e timeout;
- zero, um e múltiplos renderers em DI;
- todos os mapeamentos HTTP e falha de stream depois de `HasStarted`;
- cancelamento em cada fronteira de stage com relógio monotônico e budget de 5 segundos;
- API removida, renomeada, assinatura alterada, API opcional adicionada e mudança apenas interna;
- commit inválido, multi-scope, breaking marcado/não marcado, under-bump e over-bump com/sem decisão;
- dependência com licença permitida, desconhecida, proibida e notice obrigatório/órfão;
- SDK 10 estável exato e versões inválidas com roll-forward, wildcard ou cada marcador/casing de pre-release;
- pacote pré-release como dependência direta e em cada profundidade transitiva; lockfile adulterado/ausente e restore locked sem regeneração;
- seleção entre múltiplas versões estáveis com a maior incompatível, ausência total de candidata compatível e preservação byte a byte dos manifests/lockfiles vigentes;
- tool manifest com versão exata, floating e pre-release, provando zero execução quando inválido;
- Update Pull Request com cada campo/evidência/hash ausente ou divergente e deployment dry-run bloqueado sem aprovação manual;
- projetos com `Nullable`/Analyzer_Set divergente, `NoWarn`/`WarningsNotAsErrors`, warning, API `[Obsolete]`, símbolo banido e formatação divergente;
- metadata com API síncrona de I/O, API async sem token e cadeia que substitui/omite o token recebido;
- grafos com ciclo e fixtures para cada regra SOLID automatizável catalogada;
- defaults sem override e cada override limítrofe; combinação de identidade válida com root/base/redirect hostil e spies de zero I/O;
- diffs de comportamento/API/config/update sem teste, com documentação parcial e com todos os artefatos afetados;
- tentativa de republicar mesmo package ID/version.

### Regressão de PDF

A regressão não compara diretamente bytes do PDF, pois metadata técnica pode variar sem mudança lógica. Cada fixture aprovada mantém:

1. **snapshot semântico:** page count, texto por página, ordem, media boxes, assets e posições/tamanhos normalizados;
2. **snapshot visual:** páginas rasterizadas no container Linux fixado por digest, fontes embarcadas e rasterizador fixado; aprovação exige SSIM ≥ 0,995 e no máximo 0,1% de pixels fora da tolerância de 2/255;
3. **asserções estruturais:** header/logo/título, body sem sobreposição, footer e `page/total` em toda página;
4. **fixture multipágina:** tamanhos de body em torno de page breaks, idiomas com textos longos e temas contrastantes;
5. **parser independente:** todo PDF deve abrir, ter trailer/xref válidos e número de páginas esperado.

Mudança intencional exige atualizar baseline no mesmo commit, changelog do adapter e evidência visual no build artifact. Baseline afrouxado ou snapshot removido sem decisão documentada falha na CI.

### Qualidade e cobertura

Build Release usa o SDK .NET 10 estável/exato fixado em `global.json` e `net10.0` em todos os projetos. Antes do restore, `stable-policy` valida SDK, CPM, tool manifest e todos os lockfiles diretos/transitivos; em seguida a CI usa restore locked, restaura tools exatas, executa `dotnet format --verify-no-changes --no-restore` e só então compila com nullable, Analyzer_Set uniforme e todos os warnings como errors, incluindo XML docs e Obsolete APIs. Testes mutantes provam que floating, cada classe de pre-release, suppressions globais, analyzer divergence e formatação incorreta interrompem o pipeline antes de pack. A CI executa testes em Linux; filesystem/security e empacotamento também rodam em Windows para diferenças de path. Cobertura mede linhas/branches como diagnóstico, mas os gates normativos são: suites obrigatórias verdes, Properties 1–39 executadas, arquitetura/API compat/stable policy/change completeness válidas e nenhum baseline removido. Um teste obrigatório falho impede `pack` e `push`.

## Documentação Técnica

- Cada Class Library define `GenerateDocumentationFile=true`, `TreatWarningsAsErrors=true` e trata `CS1591` como erro em Release.
- Um analyzer valida summary, param, returns, exception e cancelamento além da simples presença de XML.
- A referência navegável é gerada por DocFX (tool manifest com versão exata) somente dos XML/assemblies produzidos no mesmo run, e recebe `PackageVersion` como metadata visível.
- Cada pacote inclui seu próprio `README.md`, XML e `CHANGELOG.md` via `PackageReadmeFile`/itens `Pack=true`.
- Snippets de README são extraídos para arquivos compiláveis ou verificados com compile tests, evitando exemplos obsoletos.
- Conteúdo mínimo: Abstractions (contratos), Core (pipeline/registry/localization/assets), QuestPdf (instalação/licença/layout/componentes/temas) e AspNetCore (DI/endpoints/resultados/status).
- `docs/compatibility-matrix.md` registra por package version: .NET 10 como versão mínima inicial e `net10.0` como TFM inicial dos quatro pacotes publicáveis; para AspNetCore, ASP.NET Core 10 como versão mínima e faixa suportada `[10.0.0,11.0.0)` na primeira linha de versão.
- O Samples_Project expõe endpoints e comandos automatizáveis para todos os cenários exigidos e não contém lógica que pertença aos pacotes.

Um verificador de impacto documental mapeia símbolos/paths públicos para README/API/sample. Alteração de comportamento documentado sem atualizar **todos** os artefatos mapeados e sem teste automatizado correspondente falha; atualização documental sem package impact permanece permitida quando afeta apenas documentação externa. A checagem compara o diff, não a alegação do commit, e cobre também configuração e procedimentos de update.

## Versionamento e Release Independentes

### Fonte de verdade

`eng/versions.json` é a única fonte editável de versões propostas:

```json
{
  "IATec.Shared.Net.Report.Abstractions": { "version": "1.0.0", "baseline": null },
  "IATec.Shared.Net.Report.Core":         { "version": "1.0.0", "baseline": null },
  "IATec.Shared.Net.Report.QuestPdf":     { "version": "1.0.0", "baseline": null },
  "IATec.Shared.Net.Report.AspNetCore":   { "version": "1.0.0", "baseline": null }
}
```

Tags independentes usam `IATec.Shared.Net.Report.Abstractions/v1.2.3` etc. O baseline é a versão estável mais recente encontrada no feed e tag correspondente; a primeira release exige decisão bootstrap. `Directory.Build.targets` injeta a versão correta por `PackageId`, impedindo versão global acidental.

### Conventional Commits e escopos

Grammar aceita:

```text
<type>(<scope>[,<scope>...])<! opcional>: <descrição>

BREAKING CHANGE: <impacto e migração>
```

Tipos: `feat|fix|docs|style|refactor|perf|test|build|ci|chore|revert`. Scopes: `abstractions`, `core`, `questpdf`, `aspnetcore`, `samples`, `tests`, `docs`, `build`, `ci`, `release`; múltiplos scopes são ordenados e sem duplicata. O validador confronta scope com paths: mudança em `src/IATec.Shared.Net.Report.Core/**` exige `core`; mudança compartilhada exige seu scope de área e os package scopes calculados quando altera artifacts. Commits de merge são ignorados como envelopes, mas seus commits alcançáveis são validados. `revert` herda e inverte o impacto do commit referido.

### Detecção de pacotes afetados

`eng/package-paths.json` mantém regras versionadas:

- path de projeto, README ou changelog → package correspondente;
- `Directory.Build.*`, licença raiz, regras de pack ou arquivos comuns distribuídos → quatro packages;
- `Directory.Packages.props` → packages que consomem a dependência alterada;
- apenas tests/samples/docs externos/CI → nenhum package, salvo quando muda conteúdo distribuído ou revela mudança associada de contrato;
- alteração de package interno adiciona dependentes ao fixed point somente quando seu range gerado, API exposta ou compatibility metadata precisa mudar.

O detector calcula por pacote desde sua própria última tag, não desde uma tag global. Saída `affected-packages.json` contém paths, SHAs e justificativa; ela alimenta changelog, version check, pack e push. Scope de commit é confirmação, nunca substitui o diff de paths.

### Cálculo SemVer

Para cada package afetado, a severidade é o máximo de:

1. **MAJOR:** diff incompatível de API; commit `!`/`BREAKING CHANGE`; remoção de TFM suportado; mudança incompatível de código/status/contrato documentado;
2. **MINOR:** `feat(package)` compatível ou adição pública compatível detectada;
3. **PATCH:** `fix`, `perf`, `refactor`, `docs`, `style`, `build`, dependência, README/changelog ou conteúdo distribuído pertinente;
4. **NONE:** alteração sem efeito no package.

O diff de API é objetivo; breaking comportamental depende do marker e revisão. Se a ferramenta encontra breaking sem marker/changelog/migração, bloqueia. A versão proposta deve ser exatamente o bump calculado. Um bump superior só passa com `eng/release-decisions/<id>.json` contendo package, commits, bump calculado/proposto, razão, aprovação e expiração; um bump inferior nunca recebe override. Cada pacote é calculado isoladamente.

### Changelog por Class Library

Cada package mantém exatamente um `CHANGELOG.md` no formato Keep a Changelog, com `Unreleased` e releases `## [x.y.z] - YYYY-MM-DD`. Entradas ficam em `Added`, `Changed`, `Deprecated`, `Removed`, `Fixed` ou `Security` e começam por SHA abreviado/link. Breaking entries contêm bloco `Migration`.

O validador estabelece bijeção entre commits pertinentes e entradas: nem commit ausente, nem entry órfã; em mudanças multi-package, cada changelog descreve somente o impacto local. A classificação de assinatura compatível/incompatível aparece no changelog. Data vem da release em UTC, não do agente. O changelog de cada package é incluído somente naquele nupkg.

## Empacotamento NuGet e Reprodutibilidade

### Central Package Management e restore

`Directory.Packages.props` ativa `ManagePackageVersionsCentrally` e contém versões exatas, sem ranges, para build/test. Todo projeto versiona `packages.lock.json`; CI usa `RestoreLockedMode=true` e falha se o lock mudar. `global.json` fixa SDK exato e desabilita roll-forward. Ferramentas locais também têm manifest/lock versionado.

Os ranges **publicados** são distintos das versões exatas de build: o target de pack `PackageDependencyRanges.targets` substitui apenas metadata do nuspec e valida o resultado. Lower bound é a versão efetivamente restaurada/validada; upper bound é a próxima major exclusiva. Assim, por exemplo, Core validado com Abstractions 1.4.2 publica `[1.4.2,2.0.0)`. QuestPdf e AspNetCore aplicam a regra a cada package IATec; QuestPdf aplica também ao QuestPDF.

Para ASP.NET Core, o pacote inclui exatamente uma `FrameworkReference` a `Microsoft.AspNetCore.App` para `net10.0` e registra no manifest de compatibilidade empacotado a faixa `[10.0.0,11.0.0)`. O inspector trata o trio `targetFramework=net10.0` + uma única framework reference + faixa declarada como contrato único e bloqueia ausência, duplicidade ou divergência. Essa representação integra ASP.NET Core 10 sem distribuir assemblies compartilhados como dependências comuns.

### Manifest e conteúdo

Os quatro `.csproj` definem PackageId, PackageVersion injetada, description, authors, `PackageLicenseExpression=MIT`, HTTPS RepositoryUrl, `RepositoryType=git`, `RepositoryCommit`, `PublishRepositoryUrl=true`, `EmbedUntrackedSources=true`, `IncludeSymbols=true`, `SymbolPackageFormat=snupkg`, `DebugType=portable`, README e changelog. Cada nupkg contém DLL, XML, README, CHANGELOG, LICENSE e notices pertinentes; cada snupkg contém PDB portátil com Source Link e commit id correspondente.

`EnablePackageValidation=true` e baseline por pacote executam no pack. O inspector pós-pack abre nupkg/snupkg, valida nuspec/ranges/conteúdo, carrega assemblies, verifica Source Link/PDB, procura tipos QuestPDF proibidos e compara versões.

### Build determinístico

Propriedades CI: `ContinuousIntegrationBuild=true`, `Deterministic=true`, `DeterministicSourcePaths=true`, `PathMap` estável, `RepositoryCommit` fixo e `DeterministicTimestamp` derivado do timestamp UTC do commit. Ambiente é container por digest, locale/timezone fixos, SDK exato e cache NuGet somente leitura após restore locked.

O gate executa duas vezes restore/build/test/pack em workspaces limpos com os mesmos inputs e compara SHA-256 de cada nupkg e snupkg. Antes da comparação, nenhum artifact é reempacotado ou mutado. Divergência produz lista de zip entries/hashes como Diagnostic_Artifact e bloqueia publicação. A mesma build canônica validada é a única promovida; nunca se recompila entre validação e push.

## Azure Pipelines

```mermaid
flowchart LR
    A[Checkout full history/tags] --> B[stable-policy: SDK/CPM/tools/lockfiles]
    B --> C[Acquire pinned SDK + exact tools]
    C --> D[Validate commits + detect affected]
    D --> E[Restore locked]
    E --> F[dotnet format verify]
    F --> G[Build Release + nullable + analyzers + XML]
    G --> H[Unit/property/integration/architecture tests]
    H --> I[API/SemVer/changelog/license/change-completeness gates]
    I --> J[Validate update evidence when applicable]
    J --> K[Pack affected only]
    K --> L[Inspect nupkg/snupkg + docs]
    L --> M[Second clean reproducibility build]
    M --> N{Hashes equal and version absent?}
    N -->|não| O[Sanitize + publish diagnostics; retain >=30 days]
    N -->|sim| P[Publish immutable packages]
    P --> Q[Separate production deployment environment]
    Q --> R{Manual approval for exact hashes?}
    R -->|não| S[Deployment blocked]
    R -->|sim| T[Deploy/promote approved artifacts]
    P --> U[Generate/publish versioned API reference]
```

- PR pipeline executa `stable-policy` antes de restore/tool, commit/path validation, restore locked, format verify, build Release, analyzers, testes, API compatibility e dry-run de release, sem pack publicável, push ou deployment.
- Update Pull Request executa o seletor em ambiente isolado, versiona pins/lockfiles/evidência e reexecuta todos os gates sobre o SHA final; a pipeline valida schema e hashes de `eng/update-evidence/<id>.json`.
- Release pipeline é acionada por tag/branch protegida, usa service connection com privilégio mínimo e secrets mascarados, e promove somente artifacts canônicos que passaram pelos mesmos gates. Deployment de produção é estágio/pipeline separado, sem compartilhar automaticamente credenciais com update/release, protegido por Azure Environment e aprovação manual vinculada aos hashes exatos.
- O primeiro gate lê `global.json`, `Directory.Packages.props`, `.config/dotnet-tools.json` e cada `packages.lock.json`; qualquer floating ou pre-release direta/transitiva falha antes de restore, build ou tool execution.
- Antes de upload, consulta o feed por `PackageId/Version`; existência bloqueia toda a operação antes do primeiro push.
- Publicação usa o conjunto canônico `affected-packages.json`. Para reduzir publicação parcial, todos os gates e a verificação de existência precedem pushes; se o feed não oferecer transação multi-package, retries são idempotentes e a ordem segue dependências. Uma falha intermediária exige incidente e nova versão para artifacts já imutavelmente publicados, nunca overwrite.
- Em falha, logs, TRX, coverage, diffs de API, manifests, inventário, package inspection e hashes sanitizados são publicados. Uma retention lease assegura no mínimo 30 dias.
- O pipeline atual de Docker não é reutilizado para NuGet; será substituído ou separado em template próprio no plano de implementação. Nenhuma mudança é feita nesta fase de design.

## Licença e Conformidade

A licença própria é o único `LICENSE` na raiz e usa SPDX `MIT`, já coerente com o arquivo existente. Todos os package manifests repetem `MIT`. `THIRD-PARTY-NOTICES.md` agrega somente avisos obrigatórios realmente distribuídos; cada nupkg recebe a projeção pertinente.

O restore gera SBOM/inventário com package, versão, relação direta/transitiva, package consumidor, SPDX, origem da evidência e obrigação de notice. `eng/allowed-licenses.json` contém allowlist e decisões documentadas. Licença ausente/desconhecida/incompatível bloqueia antes do pack; decisões têm owner e revisão. O inspector verifica em ambos os sentidos dependência↔inventário↔notice.

O README do adapter inclui link HTTPS oficial, explica Community/Professional/Enterprise e mostra como selecionar cada `QuestPdfLicenseKind`, sem recomendar juridicamente uma modalidade. O consumidor é responsável por elegibilidade e aquisição; a Startup_Validation apenas exige uma escolha suportada.

## Matriz de Rastreabilidade

| Requirement | Elementos de design | Verificação principal |
|---|---|---|
| 1. Estrutura | estrutura física, grafo, áreas, `net10.0` nos seis projetos e uma única `FrameworkReference` ASP.NET Core | architecture tests, sample E2E, Property 33 (1.22–1.23) |
| 2. Contratos | Abstractions, portas, pureza de API | Properties 2–3, metadata scan, processo isolado |
| 3. Separação/pipeline | máquina de estados e sequence diagram | Properties 4–7, stage spies |
| 4. QuestPDF | adapter, layout, components, themes, licença | Properties 8–10, renderer integration/PDF regression |
| 5. Bytes/stream | output target, stream wrapper | Properties 11–13, parser independente, throwing streams |
| 6. Registry/validação/localização | snapshots, validators, catálogos | Properties 6, 14–15 |
| 7. Assets | identifiers, local/remote policy, redaction | Properties 16–21, filesystem/HTTP integration |
| 8. ASP.NET Core | builder DI, startup, HTTP table | Properties 22–24, WebApplicationFactory |
| 9. Documentação | XML analyzer, READMEs, DocFX, Samples | Properties 25–26, doc/sample gates |
| 10. Versionamento | versions manifest, commit grammar, classifier e baseline .NET 10/ASP.NET Core 10 | Properties 27–28 e Property 33 (10.19–10.20), Git fixture tests |
| 11. Changelogs | changelog individual e bijeção | Property 29, changelog validator |
| 12. Testes/qualidade | suites, PBT, API compat, PDF baselines | execução integral dos gates descritos |
| 13. Licenças | MIT, inventário, policy, notices, QuestPDF docs | Property 30, SBOM/license inspector |
| 14. NuGet/publicação | CPM, lock, pack, determinismo, selective push | Properties 31–32, dual-build SHA-256, Azure Pipeline |
| 15. Stable-only e engenharia | `global.json`, stable selector, CPM/lockfiles/tools exatos, update evidence, `.editorconfig`, analyzers, async/cancelamento, secure defaults e change completeness | Properties 1 e 34–39; stable-policy; MSBuild/metadata/fixture tests; restore locked; format gate; pipeline approval smoke tests |

### Rastreabilidade detalhada do Requirement 15

| Critérios | Mecanismo de design | Evidência/gate |
|---|---|---|
| 15.1 | `global.json` com SDK major 10, versão completa, `rollForward=disable`, `allowPrerelease=false` | `stable-policy` pre-restore + smoke de configuração |
| 15.2, 15.4, 15.8–15.12, 15.29 | seletor SemVer descendente, classificador por sufixo/marcador/fonte, pins exatos, proibição de floating e preservação do estado sem candidata | Property 34 + catálogos/manifests/grafos mutantes |
| 15.3 | candidata só é compatível após restore, Release build, tests, analyzers, format e API compatibility no mesmo SHA/locks | Property 35 + execução integrada dos gates |
| 15.5–15.6 | regeneração controlada na seleção; `packages.lock.json` versionado; somente restore locked na PR/release | lockfile integration tests + tentativa de restore com drift |
| 15.7 | `.config/dotnet-tools.json` versionado com versão exata por tool | manifest smoke + tool-execution spy |
| 15.13 | `eng/update-evidence/<id>.json` e referência no Update_Pull_Request | schema, SHA/hash e freshness gate |
| 15.14 | reexecução integral dos gates sobre o commit final do update | pipeline integration test e artifacts do run |
| 15.15 | deployment de produção separado, sem credencial no update e com Azure Environment approval | pipeline policy smoke + dry-run sem aprovação |
| 15.16 | warnings `CS0612`/`CS0618` como errors e `BannedSymbols.txt` para obsolescência documental | Property 37 + fixtures mutantes |
| 15.17–15.20 | `.editorconfig`, nullable, Analyzer_Set central/exato, analyzer parity, format e warnings as errors sem exclusões globais | Property 37 + avaliação MSBuild/compile tests |
| 15.21–15.23 | catálogo de I/O público, assinaturas async com token e propagação por identidade | Property 36 + metadata/token spies |
| 15.24–15.25 | grafo acíclico/allowlist e catálogo versionado de regras SOLID automatizáveis | Properties 1 e 37 + architecture fixtures |
| 15.26–15.27 | factory com defaults 10 MiB/30 s/5 redirects/remoto off e validação antes de todo efeito | Property 38 + testes adversariais zero-I/O |
| 15.28 | `change-completeness` exige teste e todos os artefatos documentais afetados no mesmo diff | Property 39 + Git diff fixtures |

### Rastreabilidade de fronteiras críticas

| Garantia | Entradas influentes | Validação antes do efeito | Teste adversarial |
|---|---|---|---|
| zero I/O para asset hostil | identifier, local root, remote base | grammar e relatividade antes de provider | id válido + root divergente; id com `..`; redirect hostil |
| renderer não chamado em request inválida | todos os campos/options/output | validator integral como stage 1 | combinações mistas de campo válido/inválido + spy |
| QuestPDF não vaza | metadata pública, exceptions, logs | API scan no build + redactor antes da borda | exception contendo nomes QuestPDF como canário |
| stream ownership | destination, posição, seek/write capabilities | CanWrite antes de renderer; wrapper non-disposing | throwing/non-seekable stream em sucesso/falha |
| redirect seguro | base, scheme, host, port, Location, hop | allowlist em cada hop antes de send | hop 1 permitido + hop 2 divergente |
| publicação seletiva | tags, commits, paths, API diff, ranges | affected set assinado antes de pack/push | mudança multi-package e shared file |
| SemVer suficiente | API diff, commit marker, docs, decisão | classificador antes de pack | breaking sem marker, under/over-bump |
| diagnostics sem segredo | errors, logs, env, tool output | redaction + canary scan antes de upload | token/query/path únicos em cada fonte |
| stable-only antes da execução | SDK, CPM, tools, lockfiles diretos/transitivos, metadata da fonte | `stable-policy` antes de restore/build/tool | pre-release em cada profundidade + casing; floating; fonte marca non-stable |
| update verificável sem auto-deploy | versão atual/proposta, data, SHA, lock hashes, resultados dos gates, approval | schema/hash no PR; environment separado antes de produção | evidência stale/ausente e tentativa de deployment sem approval |
| qualidade uniforme | MSBuild efetivo, `.editorconfig`, analyzer set, warnings, APIs usadas | parity/format/compile/architecture gates antes de pack | override local, suppression global, Obsolete e ciclo mutantes |
| cancelamento ponta a ponta | método público, token de entrada, chamadas descendentes, loops | metadata na build + token identity em cada fronteira | token omitido/substituído e cancelamento entre chunks |
| mudança completa | diff de comportamento/API/config/update, testes e artefatos documentais | `change-completeness` antes de pack | teste ausente, README/XML/API/sample parcial |

## Riscos e Mitigações

| Risco | Mitigação |
|---|---|
| QuestPDF não interromper rapidamente uma renderização já iniciada | checagens entre stages, token no adapter, testes temporais e documentação do limite de dependências cooperativas |
| PDF visual variar por host/font | container por digest, fontes embarcadas, rasterizador fixo e snapshot semântico complementar |
| symlink/TOCTOU em asset local | roots confiáveis, rejeição/resolução de links por segmento, reafirmação antes de open e testes por SO |
| quebra comportamental não detectável por API diff | Conventional Commit breaking obrigatório, changelog/migração, regressão e decisão revisada |
| publicação parcial de múltiplos packages | validar tudo antes, ordem topológica, feed imutável e procedimento de nova versão, sem overwrite |
| requisito de faixa ASP.NET Core versus FrameworkReference | representar ambos no manifest/compatibility metadata e validar como unidade; revisar este ponto se o feed exigir dependência NuGet versionada literal |
| stream parcialmente escrito em falha | contrato explícito, sem success, conexão HTTP abortada e responsabilidade de descarte pelo consumidor |

## Questões de implementação já decididas

- TFM inicial: `net10.0` em todos os seis projetos; no AspNetCore_Package, integração com ASP.NET Core 10 por exatamente uma `FrameworkReference` para `Microsoft.AspNetCore.App`.
- Renderer de produção inicial: QuestPDF, com licença explícita.
- PBT: FsCheck com xUnit, mínimo 100 iterações.
- Comparação de API: tooling do SDK contra baseline de cada package.
- Documentação API: DocFX fixado em tool manifest.
- Versionamento: independente, por package tag e `eng/versions.json`.
- Output: um único caminho de renderização para stream; bytes são adaptação no Core.
- Styling: somente value objects/enums/tokens seguros; nenhum CSS/HTML/raw QuestPDF.

Se a representação da faixa ASP.NET Core no package manifest precisar ser uma dependência NuGet literal — em vez de `FrameworkReference` + metadata de compatibilidade — esse ponto deve voltar à clarificação de requisitos antes da implementação, pois distribuir `Microsoft.AspNetCore.App.Ref` como dependência de runtime seria tecnicamente inadequado.
