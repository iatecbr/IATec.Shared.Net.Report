# Plano de melhorias — IATec.Shared.Net.Report

Origem: análise geral do projeto. As fases 1 a 9 foram executadas; os itens ainda abertos (`[ ]`) dependem de decisão, de repositório remoto ou de um agente Windows.
Cada fase deve terminar com `dotnet build -c Release` e `dotnet test` verdes antes de seguir.
Itens marcados **[confirmar]** precisam ser reproduzidos com um teste antes de corrigir.

## Decisões

| # | Decisão | Estado |
|---|---------|--------|
| D1 | Destino do `IATec.Report.Framework` (net481) | **Aplicada:** pacote removido; net481 por multi-target de Abstractions, Core e QuestPdf, com código só-net481 em `src/Compat/` |
| D2 | `TableOptions.Striped` (legado) | **Aplicada (Fase 3):** removido, fica só `StripeMode` |
| D3 | Reorganizar `Abstractions/Interfaces` | **Aplicada (Fase 5):** `Models`, `Results` e `Rendering` |
| D4 | Unificar `ValidationError`/`PipelineStageError` em `ReportError` | **Aplicada (Fase 5)** |
| D5 | `RepositoryUrl` correto | **Aplicada:** `https://github.com/iatecbr/IATec.Shared.Net.Report` em `Directory.Build.props` |
| D6 | Manter `samples/_generated-pdfs/` | **Pendente:** mantido porque `docs/questpdf-feature-matrix.md` o cita como evidência |
| D7 | Nome do sufixo de enums (`Enum`) | **Com o comitê de arquitetura:** padrão Microsoft mantido até a decisão |

## Fase 1 — Higiene do repositório (sem risco)

- [x] Inicializar git e criar `.gitignore` (git init sem commit; `samples/_generated-pdfs/` mantido, ver D6).
- [x] Apagar `bin/` e `obj/` e os `.DS_Store` (`.idea/` mantido em disco, apenas ignorado).
- [ ] Decidir `samples/_generated-pdfs/` (D6): mantido, pois `docs/questpdf-feature-matrix.md` o cita como evidência.
- [x] `.junie/` removida (vazia) e ignorada.
- [x] `eng/scripts` e `eng/release-decisions` mantidas com `.gitkeep`; serão preenchidas na Fase 7.
- [x] `README.md` na raiz criado.
- [x] `tasks.md` atualizado (seção "Ainda faltando").
- [x] Corrigir `RepositoryUrl` (D5) em um único lugar (`Directory.Build.props`).
- [x] Remover todos os `#pragma warning` do código (src e tests) corrigindo a causa:
  - `NonDisposingWriteStream` (CA2213): campo `_inner` removido, usa o parâmetro do construtor primário.
  - `catch (Exception)` (CA1031) no pipeline, renderer QuestPDF, `RemoteAssetProvider` e `FileSystemAssetProvider`: `catch (Exception ex) when (ex is not OperationCanceledException)`, sem o `catch` de repasse nem `_ = ex;`. Em `CanonicalizeDirectory`, filtro `IOException or UnauthorizedAccessException`.
  - `RemoteAssetBase` (CA1056/CA1054): `BaseUrl` agora é `Uri` (API pública; construtor sem parâmetros removido) e o provider usa `OriginalString`.
  - Testes (CA1812): `DummyRenderer` e `StubDefinition` movidos para arquivos próprios, `public sealed`.
- [x] Corrigir CA1859 em `FeatureShowcaseDefinition` (`SpacingSample`/`FitSample` retornam `StackBlock`); `dotnet build -c Release` volta a passar.
- [x] Convenção de nomes de enum: mantido o padrão da Microsoft (sem sufixo `Enum`, Framework Design Guidelines e CA1711). A convenção interna de sufixar com `Enum` foi levada ao comitê de arquitetura da empresa; nada a fazer até a decisão. O rename foi aplicado e revertido. Em `SharedLayoutDocument` foram removidos os aliases `ReportPageOrientation` e `ReportTextRole` (sem conflito com o QuestPDF); `ReportPageSize`, `QuestPageSize` e `QuestDocumentMetadata` continuam necessários.
- Pendente (resolvido na Fase 2): 2 testes de arquitetura falham porque `IATec.Report.Framework` não está na allowlist (`ProjectGraphTests`, `PublicApiPurityTests`); 144 de 146 passam.

## Fase 2 — Suporte a net481 sem o pacote Framework (D1)

Premissas a confirmar (assumidas até resposta contrária): consumidor net481 roda em **x64/x86** (nativo do QuestPDF); `FrozenSet` sai da API pública em todos os targets; checagem de symlink pode ser mais limitada no net481; há CI Windows para testar net481. `AspNetCore` continua só `net10.0`.

**2.1 Remover o projeto Framework**
- [x] Excluir `src/IATec.Report.Framework` (projeto, README, CHANGELOG, `obj/bin`). `slnx`, `eng/versions.json` e README raiz atualizados; `NuGetPackagingTests`/`PublicApiPurityTests` não referenciavam o Framework além da contagem de projetos.
- [x] Tirar da `.slnx`, `eng/versions.json`, `docs/compatibility-matrix.md`, `THIRD-PARTY-NOTICES.md`, `NuGetPackagingTests`, `PublicApiPurityTests`.
- [x] Registrar a remoção (o quê, por quê, substituição por `src/Compat`) no changelog/decisão de release.

**2.2 Estrutura `src/Compat/` (única pasta com código só-net481; não é projeto)**
```
src/Compat/
  README.md        o que é, por quê, tabela API moderna -> substituto, como testar, checklist de remoção
  Compat.props     importado pelos 3 csproj; tudo condicionado a TargetFramework net481
  Polyfills/       IsExternalInit, RequiredMemberAttribute, CompilerFeatureRequiredAttribute, NullableAttributes (internal, namespace System.*)
  Shims/           Throw (ThrowIfNull/ThrowIfNullOrEmpty), NumericShims (IsFinite), EnumShims (IsDefined<T>), LockShim, helpers de coleção imutável (internal)
```
- [x] Criar a estrutura acima; arquivos entram nos projetos via `Compat.props` com `Link="Compat\..."`.
- [x] Dependências NuGet exclusivas do net481 (`System.Collections.Immutable`, `System.Threading.Tasks.Extensions`) declaradas **só** em `Compat.props`.
- [x] Todo shim e polyfill é `internal`; nenhum tipo de `Compat` na API pública.

**2.3 Regras de código**
- [x] Proibido `#if NETFRAMEWORK`/`NET481` fora de `src/Compat/` e de arquivos `*.NetFramework.cs`.
- [x] Comportamento diferente por plataforma usa helper `internal static` com um arquivo completo por plataforma (`SymbolicLinks`, `Http2Preference`); `partial` só no `NonDisposingWriteStream` (override de membro de `Stream`). Classes públicas não são `partial`.
- [x] API pública idêntica nos dois targets.

**2.4 Adaptar o código**
- [x] Multi-target `net10.0;net481` em Abstractions, Core e QuestPdf (em `Directory.Build.props`, sem repetir nos csproj).
- [x] `FrozenSet`/`FrozenDictionary` -> `ImmutableHashSet`/`ImmutableDictionary` (inclui `AssetPolicyOptions`, `RemoteAssetPolicyOptions`: mudança de API pública, antes da 1.0.0).
- [x] `Lock` -> shim; `ThrowIfNull`, `IsFinite`, `Enum.IsDefined<T>` -> shims.
- [x] Symlink e `HttpVersion` isolados em partial net481.
- [x] APIs pontuais (`ValueTask.FromResult`, `string.IsNullOrEmpty` e null-state, `Stream`/`HttpContent`/`Encoding`, `Span.Slice`) tratadas; build net481 de Abstractions, Core e QuestPdf compila com 0 avisos.
- [~] Confirmar suporte do QuestPDF em net481 (pacote 2025.1.1 traz `netstandard2.0` e `build/net4` que copia os nativos win-x64/x86; **não executado**, falta teste em Windows) (nativos win-x64/x86; AnyCPU) e documentar a restrição.

**2.5 Proteções**
- [x] Teste de arquitetura: falha se houver `#if NETFRAMEWORK`/`NET481` fora das áreas permitidas ou tipo público em `Compat`.
- [x] `ProjectGraphTests` e `Directory.Build.targets`: aceitar `net10.0;net481` nos 3 pacotes e `net10.0` nos demais; validar que `src/Compat` só entra via `Compat.props`.
- [x] Testes em net481 escritos e compilando (Fase 8). **Pendente:** executar num Windows.

**2.6 Documentação**
- [x] `src/Compat/README.md` com checklist de remoção: apagar `src/Compat/`, remover `net481` dos targets, apagar `*.NetFramework.cs`.
- [x] Atualizar READMEs dos pacotes e `docs/compatibility-matrix.md` com o suporte real a net481 (sem AspNetCore, x64/x86).

## Fase 3 — Código morto e usings


- [x] Remover usings redundantes (mantido `using System.Net.Http;` em arquivos compilados para net481, onde o `ImplicitUsings` não o inclui): `TableRow.cs`, `ReportOutputStreamWriter.cs`, `IReportRenderer.cs`, `ReportResultHttpMapper.cs`, `ReportStartupValidator.cs`, `ReportLibraryServiceCollectionExtensions.cs`, `RemoteAssetProvider.cs`, `AssetSecurityAndProvidersTests.cs`.
- [x] Ativar `dotnet_diagnostic.IDE0005.severity = warning` no `.editorconfig`. O projeto de testes passou a gerar o arquivo de documentação XML (exigido pelo IDE0005) com `CS1591` suprimido. Também removido um `using` sobrando em `ReportRegistry` e outro em `Compat/Shims`.
- [x] Removidos `ReportResultHttpMapper.FormatContentDisposition` e `ReportRegistry.GetSnapshot`.
- [x] `ThemeRegistry.Contains`/`Resolve` mantidos como API pública; `ToPipelineStageError`/`FromPipelineStageError` removidos junto da D4 (Fase 5).
- [x] `TableOptions.Striped` (D2) removido junto de `EffectiveStripeMode`, `TableStripeMode.Default` e do construtor sem parâmetros; samples, docs e testes ajustados.
- [x] `ReportOutputStreamWriter`: remover propriedade `Destination` redeclarada.
- [x] `ReportRenderOptions`: remover construtor redundante de 2 parâmetros (verificar ambiguidade de chamadas).
- [x] Pipeline: remover o check inalcançável `output.unsupported`.
- [x] Remover `ThrowIfCancellationRequested` sem efeito em `ReportStartupHostedService`.

## Fase 4 — Correções de comportamento (com teste primeiro)
- [x] Mapper HTTP por código (`ReportErrorCodes`), sem `StartsWith` por estágio: `definition.failed` e `registry.conflict` -> 500; `rendering.layout_not_found`/`theme_not_found` -> 400; `asset.timeout` -> 504; `asset.remote.download_failed`/`http_error` -> 502; `asset.read_failed` -> 500; demais erros de asset continuam 422. 19 casos cobertos em `ReportResultHttpMapperStatusTests`.
- [x] `IReportRegistry.Register(ReportIdentifier, IReportDefinition)` (não genérico) elimina a reflexão; `ReportStartupValidator` usa `IReportRegistry` (um registry customizado agora recebe as definições; teste `StartupValidationShouldRegisterDefinitionsInTheRegisteredRegistry`).
- [x] Erros de startup são `ReportError` (stage `Validation`, códigos `startup.*`).
- [x] Estrutura validada antes do trabalho caro: tabelas e layout de imagem logo após a definição (estágio `Definition`), antes de localização e assets; compatibilidade formato/fit da imagem após carregar o asset (estágio `Assets`). Testes de ordem no pipeline.
- [x] **Confirmado e corrigido** (symlink de diretório): um symlink de diretório dentro da raiz apontando para fora vazava o arquivo. `SymbolicLinks.ResolveRealPath` resolve todos os componentes (inclusive cadeias) e a raiz; 3 testes novos. No net481 qualquer reparse point abaixo da raiz falha fechado.
- [x] SSRF: `RemoteNetworkPolicy.IsPublicAddress` e o transporte protegido do Core (`RemoteAssetHttpClientFactory` / `new RemoteAssetProvider(policy, logger)`, usado pelo `AddIATecReports`) recusam loopback, rede privada, link-local, CGNAT, multicast e reservados após a resolução de DNS; `RemoteAssetPolicyOptions.AllowPrivateNetworkAddresses` (padrão `false`) libera CDNs internos. Um `HttpClient` próprio falha fechado (`asset.remote.network_protection_unavailable`) enquanto endereços privados estiverem bloqueados; no net481 o transporte protegido exige `AllowPrivateNetworkAddresses = true`.
- [x] `BoundedStreamReader` compartilhado: o buffer cresce conforme o conteúdo (antes alocava até 10 MB por asset); 14 testes.
- [x] Saída em bytes: o QuestPDF escreve direto no `MemoryStream` quando o destino é seekable e vazio, e o pipeline entrega o buffer sem `ToArray()`. Destino não seekable ou com conteúdo continua pelo caminho com buffer (3 testes novos).

## Fase 5 — Design (SOLID)
- [x] Constantes: `ReportDefaults` (`PdfMediaType`, `StandardLayoutId`, `StandardThemeId`) e `ReportRenderOptions.Standard`; códigos de erro em `ReportErrorCodes` (62 códigos) usados por providers, validadores, pipeline, registry e mapper HTTP.
- [x] `TimeProvider` injetável no pipeline (`Microsoft.Bcl.TimeProvider` só no Core/net481); teste do nome de arquivo.
- [x] Pipeline dividido: `ReportDocumentResolver` (descoberta e resolução), `DocumentStructureValidator`, `ReportBlockWalker` e `ReportOutput` (`BytesReportOutput`/`StreamReportOutput`) com seleção por tipo de destino. O pipeline só orquestra os 5 estágios.
- [x] Algoritmo de ocupação de colunas unificado: `RowSpanTracker` agora vive em Core (público, útil para renderizadores customizados) e é usado pelo `TableLayoutValidator` e pelo renderer QuestPDF. (Um `InternalsVisibleTo` Core->QuestPdf foi descartado: expõe os shims internos nos dois assemblies e gera ambiguidade.)
- [x] DI: `IReportGenerator` singleton; opções via `AddOptions<ReportLibraryOptions>().Configure(...)` (aceita `services.Configure<>` extra). **Não adotado:** `ValidateOnStart`/`IValidateOptions`, porque o `ReportStartupValidator` já agrega erros de opções, renderer e definições e roda no `IHostedService` (falha na partida).
- [x] Licença do QuestPDF: `QuestPdfReportRenderer(QuestPdfRendererOptions, ThemeRegistry?)` e `IReportLibraryBuilder.UseRenderer<T>(Func<IServiceProvider,T>)`; licença inválida vira o erro de startup `startup.renderer.failed`. Sample e READMEs atualizados. O AspNetCore continua sem referência ao QuestPDF.
- [x] D3: `Abstractions` reorganizada. `Interfaces/` só com interfaces; `AssetContent` em `Models`, `RenderReceipt` em `Results`, os 13 tipos `Resolved*` em `Rendering/` (`IATec.Shared.Net.Report.Abstractions.Rendering`). `Directory.Build.targets` e `ProjectGraphTests` atualizados.
- [x] D4: um único modelo de erro. `ValidationError` e `PipelineStageError` removidos; `ReportError` ganhou `FieldPath`, `ForField` e `Validation`. `ToPipelineStageError`/`FromPipelineStageError` removidos junto.
- [x] `PageSizeMapper` extraído de `SharedLayoutDocument` (com testes).
- [x] Margens e paddings do layout `standard` parametrizados em `ReportTheme` (9 propriedades, mesmos valores padrão).
- Decisão: `ThemeRegistry.Contains`/`Resolve` mantidos como API pública do registro de temas.

## Fase 6 — Build e configuração
- [x] Propriedades duplicadas removidas dos `.csproj` (src, samples, tests); só ficam TFMs, metadados do pacote e overrides reais.
- [x] `ContinuousIntegrationBuild` só em CI (`CI`, `TF_BUILD` ou `GITHUB_ACTIONS`); localmente o restore deixa de ser travado e `packages.lock.json` é atualizado normalmente.
- [x] `Directory.Build.targets`: mensagens em inglês; novo alvo que falha o build se um pacote não tiver entrada em `eng/versions.json`. **Decisão:** a versão continua lida do JSON por regex em tempo de avaliação (MSBuild não parseia JSON em propriedade; um inline task não roda nesse momento) e o `NuGetPackagingTests` compara o `.nupkg` com `versions.json`.
- [x] Alvos de validação do MSBuild vs `ProjectGraphTests`: **mantidos os dois de propósito**. Os alvos barram o build de quem não roda testes; os testes cobrem o que o MSBuild não alcança (ciclos, API pública, áreas por pacote, property tests do validador de grafo).
- [x] `samples/.../Program.cs` (580 linhas) dividido: `Program.cs` (setup, 150 linhas), `InvoiceEndpoints`, `CatalogEndpoints`, `FinancialEndpoints`, `CorporateFinancialEndpoints`, `FailureEndpoints`, `IndexEndpoint`, `SampleData` e `SampleCultures`.
- [x] Descrições dos pacotes em inglês (antes em português) e comentários de projeto em inglês.
- [x] Atualização de QuestPDF e xunit **avaliada, não aplicada**: QuestPDF 2026.9.2 e xunit.v3 4.0.3 exigem mudanças dedicadas (licença/matriz de recursos e migração dos testes). Registrado em `docs/compatibility-matrix.md`.

## Fase 7 — Qualidade, CI e governança
- [x] Logging: `Microsoft.Extensions.Logging.Abstractions` em Core e QuestPdf (`ILogger<T>` opcional nos construtores, mensagens por `[LoggerMessage]`). Pipeline registra falha de definição (com a exceção) e toda falha de estágio (estágio + código); providers e renderer registram as exceções que viram erros sanitizados. O `AddIATecReports` injeta os loggers. A mensagem devolvida ao cliente continua sem detalhes internos (teste). Logs usam o id lógico do asset, nunca caminho ou URL. 4 testes novos.
- [x] `azure-pipelines.yml`: restore travado, build Release, testes com cobertura (Cobertura + ReportGenerator), verificação de inventário/licenças, `dotnet pack` e job Windows x64 para net481 (aponta para o projeto de testes da Fase 8; o job só fica verde depois que ele existir).
- [x] `.config/dotnet-tools.json` com `dotnet-reportgenerator-globaltool` 5.6.1.
- [x] `eng/scripts/dependency-inventory.cs` (app de arquivo único, `dotnet run`): gera `eng/dependency-inventory.json` (8 diretas, 8 transitivas) e, com `-- --check`, falha se o inventário estiver defasado ou se uma licença não estiver em `eng/allowed-licenses.json`. As 4 exceções (QuestPDF, 2 pacotes de reference assemblies, System.ValueTuple) estão registradas em `decisions` com o motivo.
- [x] Testes adicionais: `CompositeAssetProvider` (fall-through só em not-found, fail-closed, dispose), mapeamento HTTP por código, validação de startup, registry customizado, symlink, SSRF, leitor limitado, ordem do pipeline, logging, value objects, `NonDisposingWriteStream`, `PageSizeMapper`. Redirecionamentos e limites do `RemoteAssetProvider` já tinham testes.
- [x] Cobertura medida (coverlet, net10.0): **86,3% de linhas e 80,4% de ramos**; QuestPdf 94,3%, AspNetCore 89,0%, Abstractions 85,8%, Core 85,3% (linhas). **Property tests:** 20 das 39 propriedades listadas em `.kiro/specs/.../tasks.md` têm teste FsCheck (números 1-7, 10-18, 22, 23, 25 e 31). Faltam as propriedades 8, 9, 19-21, 24, 26-30 e 32-39; decidir se cada uma ainda vale a pena (várias foram cobertas por testes de exemplo).
- [x] Job Windows do pipeline criado (Fase 8); falta executá-lo.

## Fase 8 — Testes de net481 (validam o binário net481, não o AspNetCore)

**Por que existe.** O `AspNetCore` e os testes dele rodam em `net10.0` e usam a build `net10.0` de Core e QuestPdf. Eles não executam nenhuma linha dos assemblies `lib/net481`. Os testes de lógica compartilhada são os mesmos nos dois targets; o que difere (shims e polyfills, `SymbolicLinks`, `Http2Preference`, coleções `Immutable*`, QuestPDF nativo em .NET Framework) só é exercitado por testes que rodam em net481.

**Estado: escrito e compilando; a execução em Windows ainda não aconteceu** (este ambiente é macOS). Os itens marcados "executar" dependem do job Windows do `azure-pipelines.yml` ou de uma máquina Windows.

**8.1 Projeto `tests/IATec.Shared.Net.Report.Tests.NetFramework` (net481, x64)**
- [x] Criado, referenciando só Abstractions, Core e QuestPdf (sem AspNetCore e sem Samples). `AssemblyName` igual ao do projeto net10.0 para o `InternalsVisibleTo` valer; xunit 2.9.3 e FsCheck.Xunit.
- [x] Compartilha por link os testes de `Abstractions/`, `Core/` e `QuestPdf/`. Fora ficam `AspNetCore/`, `Architecture/`, `Packaging/` e `Samples/`.
- [x] Ajustes nos testes compartilhados para compilar em net481: `ValueTask.FromResult` -> `new(...)`, overrides de `Stream` com `ReadOnlyMemory` sob `#if NET` (com o override de `byte[]` para todos os targets), shims de teste em `TestShims.cs`.
- [x] O teste de symlink (só faz sentido em net10.0) foi separado em `AssetSymlinkTests` e excluído do projeto net481.
- [x] `IsTestProject` é falso fora do Windows, então `dotnet test` da solution continua verde no macOS/Linux; o projeto compila em toda build.

**8.2 Testes novos, só de net481**
- [x] `ApiSurfaceTests`: nenhum tipo público fora de `IATec.Shared.Net.Report.*` nem com nome de shim/polyfill nos 3 assemblies net481; records, `init` e `required` funcionam; validação de nulos devolve o nome do parâmetro.
- [x] `SymbolicLinkTests`: arquivo comum servido; junction (`mklink /J`, sem admin) para fora da raiz e para dentro da raiz rejeitados com `asset.outside_root`.
- [x] `Http2PreferenceTests`: a requisição continua em HTTP/1.1.
- [x] `EndToEndTests`: pipeline completo (fallback de localização pt-BR, PNG e SVG locais, tabela com spans, pilha, quebra de página, saída em bytes e em stream, cultura não suportada, asset ausente) com QuestPDF real.
- [x] Os shims de `src/Compat` são exercitados pelos testes compartilhados em net481 (`ReadAsync(Memory)`, `CopyToAsync(ct)`, `Encoding.GetString(span)`, `IsFinite`, `Enum.IsDefined<T>`, shims de string, `ReadAsStreamAsync(ct)`), por exemplo `BoundedStreamReaderTests`, os testes de renderização com SVG e destino não seekable e os testes de download remoto.
- [ ] Executar: todos os testes acima em net481 x64.

**8.3 Consumo do pacote (fumaça)**
- [x] `tests/IATec.Shared.Net.Report.PackageSmoke` (console net481 x64) consome os `.nupkg` de um feed local (`NuGet.config` próprio) e gera um PDF; `eng/scripts/run-package-smoke.ps1` empacota, restaura e executa.
- [x] Verificado no macOS: o restore a partir dos `.nupkg` e o build do consumidor funcionam; o consumidor recebe `System.Memory`, `System.Collections.Immutable`, `System.Threading.Tasks.Extensions`, `Microsoft.Bcl.TimeProvider`, `Microsoft.Extensions.Logging.Abstractions` e o QuestPDF, com binding redirects gerados no `.exe.config`.
- [ ] Executar o console num Windows (cópia dos nativos `runtimes/win-x64/native` e geração do PDF) e repetir com `packages.config`, que exige binding redirects manuais de `System.Memory` e `System.Collections.Immutable`.

**8.4 CI**
- [x] `azure-pipelines.yml` num único job no pool Linux `IATec-Builds-Agents`: restore travado, build (net10.0 e net481), testes net10.0 com cobertura, inventário, pack e push. Validado num contêiner Linux. Os testes e o smoke test de net481 não rodam nesse pool.
- [ ] Marcar o job como obrigatório na política de branch (Azure DevOps) para PRs que toquem `src/Compat/**` ou `*.NetFramework.cs`.

**8.5 Critério de saída**
- [ ] Executar em Windows (o pool de CI é Linux): testes compartilhados + testes de 8.2 + smoke em net481 x64.
- [ ] Trocar "compila, não executa" por "testado em net481 x64" em `src/Compat/README.md` e `docs/compatibility-matrix.md`.
- [ ] Registrar em `src/Compat/README.md` qualquer exceção por plataforma que apareça.

## Fase 9 — Conversão de imagem para PDF e preparação do release 1.0.0
- [x] `ImageToPdfConverter` em `IATec.Shared.Net.Report.QuestPdf` (`Convert` para bytes e `ConvertAsync` para `Stream`; PNG, JPEG, BMP, WebP e SVG; 1 página por imagem).
  - `ImageToPdfOptions`: `Fixed` (tamanho predefinido ou custom, orientação automática ou explícita, margem, `Contain`/`Fill`) e `FitToImage` (tamanho em pixels, `Dpi`, só raster); metadados do PDF.
  - Validação de entrada: limite de 10 MiB, formato por assinatura, decodificação e opções; erros `image_to_pdf.*` em `ReportErrorCodes`.
  - Leitura de largura/altura pelo cabeçalho (`ImageDimensions`: PNG, JPEG, BMP, WebP), pois o QuestPDF 2025.1.1 não expõe o tamanho.
  - Arquivos nas áreas existentes (`Renderers`, `Documents`, `Components`) para respeitar a spec; shim `Stream.WriteAsync(ReadOnlyMemory<byte>, ct)` em `src/Compat`.
- [x] Testes: 21 do conversor, 9 de dimensões, 3 do endpoint de exemplo (330 testes no total passando).
- [x] Endpoint de exemplo `POST /tools/image-to-pdf` (`ImageToPdfEndpoints`) e entrada no índice.
- [x] Documentação: README do QuestPdf (seção "Image to PDF"), `src/Compat/README.md` e changelogs.
- [x] Changelogs: `[Unreleased]` vazio e uma única entrada `[1.0.0] - 2026-12-02` por pacote (a versão nunca foi publicada, então o histórico interno foi consolidado).
- [x] Renomeação para o padrão da empresa: projetos, pastas, namespaces, `PackageId`, solução e pipeline passaram de `IATec.Report.*` para `IATec.Shared.Net.Report.*`; os testes viraram `...Tests.NetCore` e `...Tests.NetFramework`.
  - `InternalsVisibleTo` de Core, QuestPdf e AspNetCore lista os dois assemblies de teste; o projeto net481 deixou de usar o nome de assembly do projeto net10.0.
  - `TestShims` foi para o namespace pai comum `IATec.Shared.Net.Report.Tests`.
  - `CA1716` desligado no `.editorconfig`: `Shared` é palavra reservada do Visual Basic.
  - Textos, READMEs, docs, mensagens e metadados dos exemplos agora usam `IATec.Shared.Net.Report`; `.kiro/` teve só os nomes de projeto atualizados (o design ainda descreve o pacote `Framework`, substituído por `src/Compat`).
- [x] Versão `1.0.0-rc.1` em `eng/versions.json` (os 4 pacotes) para validar o pipeline de release antes da `1.0.0`; changelogs e matriz de compatibilidade acompanham. A versão final `1.0.0` foi aplicada em 2026-12-03 (versions.json, changelogs e matriz de compatibilidade).
- [ ] Conversão Word (`.docx`) para PDF: **a decidir** (motor LibreOffice, Aspose/Syncfusion ou OpenXML; depende de plataforma, licença e complexidade dos documentos).
- [x] Pipeline no modelo da biblioteca de referência (`trigger: main`, `pr: none`, pool `IATec-Builds-Agents`, `NuGetCommand@2` para `IATec.Community`), sem `setup-nuget.sh` nem grupo `nuget-credentials`; restore travado em CI (`RestoreLockedMode`).
- [x] Remote `origin` (`https://github.com/iatecbr/IATec.Shared.Net.Report`) e branch `WI/673844` a partir da `main` remota; PR ainda não criado.
## Ordem recomendada e risco

| Fase | Risco | Quebra API pública? |
|------|-------|---------------------|
| 1 | Baixo | Não |
| 2 | Médio/Alto | Remove pacote; `FrozenSet` sai da API pública; multi-target |
| 3 | Baixo | Sim, se remover `Striped` ou tipos públicos sem uso |
| 4 | Médio | Muda status HTTP e erros |
| 5 | Médio/Alto | Sim (namespaces, erros, DI) |
| 6 | Baixo | Não |
| 7 | Baixo | Não |
| 8 | Baixo (testes e CI) | Não; escrita e compilação feitas, execução exige agente Windows |
| 9 | Baixo | Só adiciona API (conversor de imagem e códigos de erro) |

Como a versão 1.0.0 ainda não foi publicada, as quebras de API das fases 3 e 5 devem ser feitas **antes** do primeiro release.
