# Implementation Plan: iatec-report-library

## Overview

Este plano implementa a nova solution .NET 10 (`net10.0`) em C#, preservando os limites arquiteturais definidos, construindo primeiro contratos e infraestrutura, depois Core, QuestPDF, ASP.NET Core 10 via `FrameworkReference` `Microsoft.AspNetCore.App`, documentação, governança de release, testes e publicação seletiva. Cada tarefa produz ou valida código integrado ao estágio anterior; nenhuma tarefa executa deploy manual, aceite humano ou atividade organizacional.

## Status (atualizado após verificação de build/testes)

> Legenda: `[x]` concluída e verificada · `[~]` parcialmente implementada (faltam partes) · `[ ]` não iniciada.
>
> Estado em revisão: a solution compila em Release (`net10.0` e `net481`, warnings tratados como erro) e os 330 testes do projeto `Tests.NetCore` passam. Os testes de `net481` (`Tests.NetFramework`) compilam, mas só executam em Windows (job `windows_net481` do `azure-pipelines.yml`). O fluxo end-to-end foi executado com sucesso (geração real de PDF via HTTP), usando o SDK 10.0.402.
>
> **Implementado e verificado:**
> - `Abstractions` (contratos completos) e `Core` (Registry, Validation, Localization, Assets local/remoto, Generation Pipeline). O `Core` não compilava e foi corrigido nesta sessão; os testes de arquitetura também foram consertados (raiz da solution e parsing de ProjectReference multiplataforma).
> - `QuestPdf` adapter: configuração/licença explícita, temas tipados, tradução de blocos, SharedLayout multipágina e `QuestPdfReportRenderer` (buffer seekable + cópia assíncrona ao destino, falhas sanitizadas).
> - `AspNetCore`: `AddIATecReports` + builder (`AddDefinition`, `UseRenderer`), lifetimes, `StartupValidation` (renderer único, culturas/fallback, asset policy) e mapeamento HTTP (200/PDF/Content-Disposition e 400/404/422/500 com Problem Details).
> - `Samples`: app ASP.NET Core 10 com endpoints de bytes e stream. Verificado em execução: ambos retornam 200 `application/pdf` (PDF 1.7, 1 página); a localização com fallback pt-BR -> en-US foi observada.
> - Bug corrigido: `<description>` minúsculo no csproj do AspNetCore (NuGet ignorava a descrição) -> `<Description>`.
>
> - Migração para FluentResults (task 19): o tratamento de erros tratáveis passou do modelo de tipos ad-hoc (`ReportResult`/`AssetResolution`/`LocalizationResult`/`DefinitionResolution`/`RegistrationResult`) e dos throws de domínio (`ReportRenderException`, `ReportStartupException`, `InvalidDataException` de asset) para `Result`/`Result<T>` com `ReportError : Error` (código/stage/metadados estáveis). `Exception` ficou reservada a erros não tratáveis (guardas `ArgumentNullException`, `NotSupportedException` de `Stream`, `OperationCanceledException`). Contratos (`IReportGenerator`/`IReportRenderer`/`IAssetProvider`/`ILocalizationService`/`IReportRegistry`) agora retornam `Result`. Verificado: build Release limpo, 40 testes verdes e geração de PDF end-to-end (bytes e stream) retornando 200.
>
> > - Qualidade/refatoração (tasks 15–18) concluídas: código 100% em inglês (incluindo mensagens de erro, com `Code`/chaves de contrato preservados); um único tipo por arquivo em todos os projetos; construtores primários adotados nos serviços/wrappers seguros; e Samples cobrindo cada capacidade (bytes, stream, theme, localização com fallback, todos os tipos de bloco + asset local, tabela corporativa complexa com imagens/gráfico SVG e os ramos de falha 400/404/422/500/499), com README.
>
> **Ainda faltando (ver `docs/improvement-plan.md`):** executar os testes e o smoke test de net481 em Windows (o pool de CI é Linux); abrir o PR da branch `WI/673844`; decisão D6 sobre `samples/_generated-pdfs/`; validadores de governança de versões/commits/changelogs (grupo 9) e property tests restantes; `docs/api`. Já existem: CI (`azure-pipelines.yml`), `.config/dotnet-tools.json`, `eng/scripts` (inventário de dependências e smoke test), `eng/dependency-inventory.json` real, suporte a `net481` por multi-target (`src/Compat`, sem projeto `Framework`), helper de streaming (`ReportResultHttpMapper.StreamAsync`) e conversão de imagem para PDF (`ImageToPdfConverter`). O pacote `IATec.Report.Framework` previsto no design foi substituído por `src/Compat` (decisão D1).

## Tasks

- [~] 1. Criar a base da solution e os controles arquiteturais
  - [x] 1.1 Criar a solution e os seis projetos .NET 10
    - Criar `iatec-report-library.sln`, as quatro Class Libraries, `IATec.Shared.Net.Report.Tests.NetCore` e a aplicação ASP.NET Core 10 `IATec.Shared.Net.Report.Samples`, sem projetos adicionais.
    - Criar somente as áreas funcionais de primeiro nível permitidas em cada pacote e habilitar nullable e implicit usings.
    - Declarar `net10.0` como o único Target Framework dos seis projetos.
    - Adicionar uma verificação automatizada que falhe se projetos, áreas funcionais ou Target Frameworks divergirem da estrutura especificada.
    - _Requirements: 1.1, 1.2, 1.3, 1.4, 1.5, 1.6, 1.7, 1.8, 1.9, 1.10, 1.11, 1.22_

  - [~] 1.2 Configurar build compartilhado, SDK .NET 10 e ferramentas fixadas
    - Feito: `global.json` (SDK 10.0.402), `Directory.Build.props/targets`, warnings-as-errors + XML docs em Release. Falta: tool manifest (`.config/dotnet-tools.json`), fixação de locale/timezone/path-mapping determinístico.
    - Criar `global.json`, `Directory.Build.props`, `Directory.Build.targets` e o tool manifest com versões exatas, fixando uma versão do SDK .NET 10 e desabilitando roll-forward.
    - Configurar `net10.0`, build determinístico, warnings como errors em Release e geração de XML documentation.
    - Fixar locale, timezone, path mapping e propriedades de CI que removam variação ambiental observável.
    - _Requirements: 1.22, 9.7, 9.8, 10.19, 12.18, 14.14, 14.18, 14.19_

  - [x] 1.3 Configurar referências de projeto e ASP.NET Core 10 conforme a allowlist
    - Adicionar somente as referências permitidas entre Abstractions, Core, QuestPdf, AspNetCore, Tests e Samples.
    - Adicionar ao `IATec.Shared.Net.Report.AspNetCore` exatamente uma `FrameworkReference` para `Microsoft.AspNetCore.App`, sem referência de pacote runtime ao shared framework, e garantir que Samples consuma ASP.NET Core 10.
    - Implementar teste de arquitetura que leia `ProjectReference`, `FrameworkReference` e Target Framework e rejeite toda aresta, duplicidade ou baseline não autorizada.
    - _Requirements: 1.12, 1.13, 1.14, 1.15, 1.16, 1.17, 1.18, 1.19, 1.22, 1.23, 10.19, 10.20_

  - [~] 1.4 Criar arquivos-base de governança e diretórios de engenharia
    - Feito: `eng/` (versions.json, package-paths.json, allowed-licenses.json, dependency-inventory.json placeholder), `docs/`, `NuGet.config`, `LICENSE`. Falta: scripts/decisões reais em `eng/scripts` e `eng/release-decisions` (vazios), inventário de dependências preenchido.
    - Criar `eng/`, `docs/`, diretórios de scripts e decisões, `NuGet.config`, inventários e manifests inicialmente válidos.
    - Preservar exatamente um `LICENSE` na raiz e preparar os arquivos compartilhados para empacotamento e release.
    - _Requirements: 10.8, 10.9, 13.1, 13.2, 13.7, 14.10_

  - [ ] 1.5 Escrever o property test do grafo de projetos permitido e acíclico
    - **Property 1: Grafo de projetos permitido e acíclico**
    - Gerar grafos válidos e mutações com arestas extras ou ciclos, comprovando que a verificação aceita se, e somente se, todas as arestas pertencem à allowlist e o grafo é acíclico.
    - **Validates: Requirements 1.12, 1.13, 1.14, 1.15, 1.16, 1.17, 1.18, 1.19, 15.24**

  - [ ] 1.6 Escrever o property test da baseline de plataforma
    - **Property 33: Baseline de plataforma coerente**
    - Gerar configurações candidatas da solution e linhas da matriz de compatibilidade, verificando `net10.0` exclusivo nos seis projetos, exatamente uma `FrameworkReference` para `Microsoft.AspNetCore.App` no AspNetCore_Package, .NET 10 mínimo e faixa ASP.NET Core `[10.0.0,11.0.0)`.
    - **Validates: Requirements 1.22, 1.23, 10.19, 10.20**

- [~] 2. Implementar contratos públicos no Abstractions
  - [x] 2.1 Implementar identificadores, erros e value objects básicos
    - Criar `ReportIdentifier`, `AssetIdentifier`, `LocalizationKey`, identificadores de tema/layout e erros de validação com limites e comparação ordinal.
    - Garantir construção sem exceção de domínio para entradas inválidas e coleções de detalhes públicos em allowlist.
    - _Requirements: 2.1, 5.8, 6.1, 6.2, 6.3, 7.4, 7.5_

  - [x] 2.2 Implementar requisições, outputs e resultados
    - Criar `ReportRequest<TData>`, `ReportOutputTarget`, `ReportRenderOptions`, `ReportResult`, `ReportContent`, `PipelineStage` e `PipelineStageError` como contratos imutáveis.
    - Impedir representação de sucesso sem filename, `application/pdf` e conteúdo coerente com bytes ou stream.
    - _Requirements: 2.1, 2.5, 3.15, 3.16, 3.17, 5.1, 5.2, 5.9_

  - [x] 2.3 Implementar a árvore lógica tipada de relatórios
    - Criar `ReportDocument`, metadata e blocos fechados de texto, tabela, imagem, stack e quebra de página.
    - Usar somente enums, tokens e value objects próprios; não expor HTML, CSS, callbacks, dicionários livres ou tipos QuestPDF.
    - Preservar ordem observável e coleções read-only.
    - _Requirements: 2.2, 2.5, 3.1, 4.3, 4.8, 4.9, 4.10_

  - [x] 2.4 Implementar definições, documentos resolvidos e portas públicas
    - Criar `IReportDefinition`, `IReportRegistry`, `ILocalizationService`, `IAssetProvider`, `IReportRenderer` e `IReportGenerator`.
    - Criar `ResolvedReportDocument`, `AssetContent`, receipts e resultados tipados sem caminho, URL ou dependência do renderer.
    - Incluir `CancellationToken` como último parâmetro em todas as operações assíncronas.
    - _Requirements: 2.1, 2.2, 3.1, 4.3, 7.9, 8.16_

  - [ ] 2.5 Documentar e validar toda a API pública do Abstractions
    - Adicionar XML documentation a tipos, membros, parâmetros, retornos, exceções e comportamento de cancelamento.
    - Criar compile checks que tratem documentação ausente como erro em Release.
    - _Requirements: 9.1, 9.2, 9.3, 9.4, 9.5, 9.6, 9.7, 9.8_

  - [ ] 2.6 Escrever o property test de pureza recursiva da API pública
    - **Property 2: Pureza recursiva da API pública**
    - Inspecionar metadata recursiva de bases, interfaces, assinaturas, genéricos, constraints, atributos, delegates, eventos, fields e properties fora do adapter.
    - **Validates: Requirements 2.2, 2.3, 2.4, 2.6, 2.7, 2.8, 4.3, 12.6**

  - [ ] 2.7 Escrever o property test da gramática de AssetIdentifier
    - **Property 17: Gramática de AssetIdentifier**
    - Gerar strings dentro e fora dos limites, absolutas, com segmentos `..` e caracteres proibidos.
    - **Validates: Requirements 7.4, 7.5**

- [~] 3. Implementar Registry, Validation e Localization no Core
  - [x] 3.1 Implementar o ReportRegistry concorrente
    - Implementar snapshots imutáveis e operações atômicas `Register`, `Resolve`, `Remove` e `Replace` com `StringComparer.Ordinal`.
    - Retornar códigos estáveis para conflito, ausência e tipo incompatível, preservando o estado anterior em conflito.
    - _Requirements: 3.7, 6.1, 6.2, 6.3, 6.4, 6.5, 6.6, 6.7_

  - [x] 3.2 Implementar validação determinística de requests
    - Validar todos os campos, data, cultura, output, stream e opções antes de qualquer serviço posterior.
    - Acumular todos os erros e ordená-los por field path, code e message em ordem ordinal.
    - Rejeitar opções desconhecidas em vez de ignorá-las.
    - _Requirements: 3.2, 3.9, 5.8, 6.8, 6.9, 6.16, 12.9_

  - [x] 3.3 Implementar localização em lote com default e fallback
    - Implementar catálogos read-only, culturas suportadas, default e fallback normalizados por `CultureInfo.Name`.
    - Resolver chaves em ordem estável e retornar códigos com cultura, fallback e chave quando aplicável.
    - Não usar a cultura corrente da thread.
    - _Requirements: 3.4, 6.10, 6.11, 6.12, 6.13, 6.14, 6.15, 6.17_

  - [ ] 3.4 Escrever unit tests de identificadores e Registry
    - Cobrir limites 0/1/128/129, conflito sem mutação, substituição, remoção e incompatibilidade de tipo.
    - _Requirements: 6.1, 6.2, 6.3, 6.4, 6.5, 6.6, 6.7, 12.3_

  - [ ] 3.5 Escrever unit tests de validação e localização
    - Cobrir campos obrigatórios, opções desconhecidas, stream read-only, culturas default/suportada/desconhecida e fallback presente/ausente.
    - Verificar ordem estável e ausência de chamadas posteriores com spies.
    - _Requirements: 3.9, 5.8, 6.8, 6.9, 6.10, 6.11, 6.12, 6.13, 6.14, 6.15, 6.16, 6.17_

  - [ ] 3.6 Escrever o property test de validação completa, estável e sem efeitos
    - **Property 6: Validação completa, estável e sem efeitos**
    - Gerar combinações mistas de campos/opções inválidos e comprovar conjunto ordenado e zero chamadas posteriores.
    - **Validates: Requirements 3.9, 6.8, 6.9, 6.16, 12.9**

  - [ ] 3.7 Escrever o property test da máquina de estados do Registry
    - **Property 14: Máquina de estados do Registry**
    - Comparar sequências geradas de operações contra um modelo de mapa ordinal.
    - **Validates: Requirements 6.1, 6.4, 6.5, 6.6, 6.7, 12.3**

  - [ ] 3.8 Escrever o property test de localização determinística
    - **Property 15: Resolução de localização determinística**
    - Gerar catálogos, culturas e chaves, verificando seleção, fallback, erro completo e repetibilidade.
    - **Validates: Requirements 6.10, 6.11, 6.12, 6.13, 6.14, 6.15, 6.17, 12.4**

- [~] 4. Implementar gestão segura de assets no Core
  - [x] 4.1 Implementar opções e validação da AssetPolicy
    - Criar snapshots imutáveis para raízes, formatos, tamanho e política remota.
    - Validar origem disponível, formatos, 1 byte–10 MiB, allowlists e timeout remoto de 1–120 segundos.
    - Manter transporte remoto não inicializado enquanto desabilitado.
    - _Requirements: 7.1, 7.2, 7.3, 7.16, 7.17, 7.18, 7.19, 7.20_

  - [x] 4.2 Implementar o provider de assets locais
    - Validar identifier antes de I/O, canonicalizar com contenção em raiz e tratar symlink/reparse point por sistema operacional.
    - Ler no máximo `MaxAssetBytes + 1`, parar no primeiro byte excedente e detectar formato por assinatura.
    - Retornar conteúdo sem origem física.
    - _Requirements: 7.6, 7.7, 7.8, 7.9, 7.10, 7.11, 7.12_

  - [x] 4.3 Implementar o provider de assets remotos fail-closed
    - Usar `IHttpClientFactory`, `ResponseHeadersRead`, redirect automático desabilitado e base remota previamente registrada.
    - Validar esquema, host, porta e user-info antes de cada conexão e de cada redirect; limitar a cinco redirects.
    - Aplicar timeout próprio e leitura até `min(RemoteMaxBytes, 10 MiB) + 1`, inclusive para resposta chunked.
    - _Requirements: 7.16, 7.17, 7.18, 7.19, 7.20, 7.21, 7.22, 7.23, 7.24, 7.25_

  - [ ] 4.4 Implementar erros, logs e redaction de assets
    - Criar redactor por allowlist para erros e logs estruturados.
    - Omitir bytes, paths completos, URI/query, credenciais e Authorization, preservando somente identificadores e metadados seguros.
    - _Requirements: 7.13, 7.14, 7.15, 14.24_

  - [ ] 4.5 Escrever testes de integração de assets locais e remotos
    - Cobrir paths Windows/Unix, traversal, separadores, case sensitivity, symlink/reparse point, assinaturas, limites e erro antes de I/O.
    - Cobrir Content-Length falso/ausente, chunks, timeout, redirects 5/6 e troca de esquema/host/porta com handler instrumentado e servidor loopback.
    - _Requirements: 7.6, 7.7, 7.8, 7.10, 7.11, 7.12, 7.20, 7.21, 7.22, 7.23, 7.24, 7.25, 12.5, 12.10_

  - [ ] 4.6 Escrever o property test dos limites da AssetPolicy
    - **Property 16: Limites da Asset Policy**
    - Gerar configurações locais/remotas nos limites e fora deles.
    - **Validates: Requirements 7.1, 7.2, 7.3, 7.17, 7.18, 7.19**

  - [ ] 4.7 Escrever o property test de zero I/O para identifier hostil
    - **Property 18: Identificador hostil causa zero I/O**
    - Instrumentar filesystem, DNS, HTTP e renderer e verificar zero chamadas para toda classe hostil.
    - **Validates: Requirements 7.6, 7.7, 7.8, 12.10**

  - [ ] 4.8 Escrever o property test de leitura local confinada e limitada
    - **Property 19: Leitura local confinada e limitada**
    - Gerar árvores de paths e conteúdos, verificando contenção, `limite + 1` e assinatura permitida.
    - **Validates: Requirements 7.9, 7.10, 7.11, 7.12**

  - [ ] 4.9 Escrever o property test de política remota por hop
    - **Property 21: Política remota fail-closed por hop**
    - Gerar cadeias de redirects e chunks; provar validação prévia, limite de hops e tamanho efetivo.
    - **Validates: Requirements 7.20, 7.21, 7.22, 7.23, 7.25**

- [~] 5. Implementar a Generation Pipeline no Core
  - [x] 5.1 Implementar a máquina de estados linear do pipeline
    - Orquestrar exatamente Validation → Definition → Localization → Assets → Rendering.
    - Materializar uma única definição e encerrar antes da próxima etapa na primeira falha.
    - Resolver localization keys e asset identifiers distintos em lote antes do renderer.
    - _Requirements: 3.2, 3.3, 3.4, 3.5, 3.6, 3.7, 3.8, 3.9, 3.10, 3.11, 3.12, 3.13, 3.14_

  - [x] 5.2 Implementar bytes, stream e ownership do destino
    - Usar um único caminho de renderização para stream e adaptar bytes com `MemoryStream`.
    - Criar wrapper que delega escrita sem seek, close, dispose ou flush final e começa na posição atual.
    - Preservar o prefixo e manter o stream aberto em sucesso/falha; converter falha de escrita em erro sem sucesso.
    - _Requirements: 5.1, 5.2, 5.5, 5.6, 5.8, 5.9, 5.10, 5.11, 5.12_

  - [x] 5.3 Implementar cancelamento e mapeamento sanitizado de falhas
    - Verificar o token antes/depois de cada stage e propagá-lo a todas as portas assíncronas.
    - Converter falhas esperadas no stage correto, não capturar falhas fatais e nunca converter cancelamento em sucesso.
    - _Requirements: 3.10, 3.11, 3.12, 3.13, 8.16, 8.17, 12.16, 12.17_

  - [ ] 5.4 Escrever testes unitários e de integração do pipeline
    - Cobrir sucesso completo, erro isolado em cada stage, stream read-only, escrita parcial e cancelamento em cada fronteira.
    - Usar spies para comprovar cardinalidade, ordem, curto-circuito e encerramento em até cinco segundos após observar cancelamento.
    - _Requirements: 12.1, 12.2, 12.9, 12.16, 12.17_

  - [ ] 5.5 Escrever o property test de renderer substituível
    - **Property 3: Renderer substituível**
    - Executar Core/Abstractions em processo sem QuestPDF com renderers determinísticos gerados.
    - **Validates: Requirements 2.9, 2.10, 12.7**

  - [ ] 5.6 Escrever o property test de ordem e curto-circuito
    - **Property 4: Ordem e curto-circuito do pipeline**
    - Gerar uma falha em cada stage e verificar que o trace é prefixo sem repetição.
    - **Validates: Requirements 3.2, 3.3, 3.4, 3.5, 3.6, 3.14**

  - [ ] 5.7 Escrever o property test de cardinalidade de definição e resultado
    - **Property 5: Cardinalidade de definição e resultado**
    - Verificar uma resolução e exatamente um sucesso para toda registration compatível concluída.
    - **Validates: Requirements 3.7, 3.8**

  - [ ] 5.8 Escrever o property test dos invariantes de sucesso
    - **Property 7: Invariantes de sucesso**
    - Gerar saídas válidas e verificar media type, filename e variante correspondente ao target.
    - **Validates: Requirements 3.15, 3.16, 3.17**

  - [ ] 5.9 Escrever o property test de posição e prefixo de stream
    - **Property 12: Posição e prefixo de stream**
    - Gerar streams graváveis com prefixos e posições iniciais variadas e comparar o prefixo byte a byte.
    - **Validates: Requirements 5.5, 5.6**

  - [ ] 5.10 Escrever o property test de ownership do stream
    - **Property 13: Ownership do stream**
    - Instrumentar seek, flush, dispose e close em sucesso e falha.
    - **Validates: Requirements 5.10, 5.11, 5.12**

- [~] 6. Implementar o adapter QuestPDF
  - [x] 6.1 Configurar o pacote QuestPDF e a seleção explícita de licença
    - Adicionar QuestPDF somente ao projeto adapter com versão exata centralizada.
    - Implementar `QuestPdfLicenseKind`, options e startup validation sem valor default, aceitando apenas modalidades suportadas.
    - Configurar o mecanismo uma única vez no startup e retornar códigos identificáveis para ausência/valor inválido.
    - _Requirements: 4.1, 4.2, 4.11, 4.12, 4.13_

  - [x] 6.2 Implementar temas tipados e sua resolução
    - Implementar tipografia, paletas RGB/ARGB, espaçamento, bordas e fontes por alias com limites validados.
    - Resolver tema/layout por identificadores conhecidos sem alterar `IReportDefinition`.
    - _Requirements: 4.4, 4.7, 4.8, 4.9, 4.10_

  - [x] 6.3 Implementar tradutores de componentes lógicos
    - Traduzir internamente texto, tabela, imagem, stack e page break para QuestPDF.
    - Manter todos os tipos QuestPDF internos e tornar componentes reutilizáveis idempotentes sob o mesmo tema.
    - _Requirements: 4.2, 4.3, 4.4, 4.7_

  - [x] 6.4 Implementar o SharedLayout multipágina
    - Compor header com logo/título/slot, body sem sobreposição, footer institucional e `página/total` em todas as páginas.
    - Preservar estrutura e tema a cada repetição.
    - _Requirements: 4.4, 4.5, 4.6, 4.7_

  - [x] 6.5 Implementar o QuestPdfReportRenderer
    - Traduzir somente `ResolvedReportDocument`, escrever no stream fornecido e retornar receipt coerente.
    - Converter falhas conhecidas em `rendering.failed` e sanitizar nomes de assemblies, namespaces e tipos QuestPDF da saída pública.
    - _Requirements: 4.1, 4.2, 4.14, 4.15, 5.1, 5.2_

  - [ ] 6.6 Criar testes estruturais e regressão PDF
    - Criar fixtures multipágina, textos longos e temas contrastantes com parser independente.
    - Validar snapshot semântico, estrutura header/body/footer/paginação e snapshot visual no ambiente fixado, sem comparar bytes brutos.
    - Falhar se baseline for removido ou limiar for afrouxado sem decisão versionada.
    - _Requirements: 4.5, 4.6, 4.7, 5.3, 5.4, 12.13_

  - [ ] 6.7 Escrever o property test de repetição de layout e tema
    - **Property 8: Repetição consistente de layout e tema**
    - Gerar documentos multipágina e componentes repetidos, comparando estrutura e atributos visuais.
    - **Validates: Requirements 4.5, 4.6, 4.7**

  - [ ] 6.8 Escrever o property test de independência do tema
    - **Property 9: Tema independente da definição**
    - Trocar temas válidos e comprovar que somente atributos visuais resolvidos mudam.
    - **Validates: Requirements 4.8, 4.9, 4.10**

  - [ ] 6.9 Escrever o property test de sanitização do adapter
    - **Property 10: Sanitização do adapter**
    - Injetar canários com nomes QuestPDF em falhas e verificar ausência na interface pública.
    - **Validates: Requirements 4.14, 4.15**

  - [ ] 6.10 Escrever o property test de equivalência bytes/stream
    - **Property 11: Completude e equivalência dos transportes**
    - Gerar ambos os targets, parsear PDFs e comparar conteúdo lógico após normalizar metadata técnica.
    - **Validates: Requirements 5.1, 5.2, 5.3, 5.4, 5.7, 12.8**

- [~] 7. Implementar integração ASP.NET Core
  - [x] 7.1 Implementar builder e extensões de DependencyInjection
    - Registrar pipeline, registry, localization, assets e renderer por interfaces públicas.
    - Implementar `AddIATecReports`, `AddDefinition`, `UseRenderer` e integração `UseQuestPdf` sem referência AspNetCore → QuestPdf.
    - Aplicar os lifetimes definidos e impedir definitions que capturem serviços scoped.
    - _Requirements: 8.1, 8.2, 1.15, 1.16_

  - [x] 7.2 Implementar StartupValidation completa
    - Validar exatamente um renderer, licença quando adapter presente, culturas/default/fallback e AssetPolicy antes de requests.
    - Agregar opções inválidas por nome lógico sem expor segredo.
    - _Requirements: 4.11, 4.12, 4.13, 8.2, 8.3, 8.4, 8.5, 8.6_

  - [x] 7.3 Implementar HTTP results para bytes e falhas pré-resposta
    - Mapear sucesso para 200/PDF e filename normalizado em `Content-Disposition`.
    - Mapear Validation 400, Definition not found 404, Asset 422 e Rendering 500 com Problem Details e códigos estáveis.
    - Rejeitar ou normalizar CR/LF e sintaxe perigosa no filename.
    - _Requirements: 8.7, 8.8, 8.9, 8.11, 8.12, 8.13, 8.14_

  - [~] 7.4 Implementar streaming HTTP, abort e cancelamento
    - Feito no Samples: escrita direta em `HttpResponse.Body`, propagação de `RequestAborted` ao pipeline e fallback de erro antes de `HasStarted`. Falta extrair um helper reutilizável no AspNetCore_Package e cobrir abort pós-`HasStarted` com teste.
    - Escrever diretamente em `HttpResponse.Body`, definir headers antes da renderização e abortar se uma falha ocorrer após `HasStarted`.
    - Passar exatamente `HttpContext.RequestAborted` ao pipeline e nunca sinalizar sucesso após cancelamento.
    - _Requirements: 8.10, 8.15, 8.16, 8.17_

  - [ ] 7.5 Escrever integration tests de DI, startup e HTTP results em ASP.NET Core 10
    - Usar TestServer/WebApplicationFactory sobre `net10.0` para zero/um/múltiplos renderers, todas as opções obrigatórias e todos os status.
    - Cobrir bytes, stream, filename hostil, falha depois de `HasStarted`, abort e cancelamento.
    - Verificar que a aplicação de teste resolve ASP.NET Core 10 pelo shared framework configurado, sem pacote runtime duplicado.
    - _Requirements: 1.22, 1.23, 8.2, 8.3, 8.4, 8.5, 8.6, 8.7, 8.8, 8.9, 8.10, 8.11, 8.12, 8.13, 8.14, 8.15, 8.16, 8.17, 10.20, 12.11, 12.12_

  - [ ] 7.6 Escrever o property test de startup completo
    - **Property 22: Cardinalidade e completude do startup**
    - Gerar combinações de descriptors e options e comparar aceitação com o modelo de configuração.
    - **Validates: Requirements 8.2, 8.3, 8.4, 8.5, 8.6**

  - [ ] 7.7 Escrever o property test de Content-Disposition seguro
    - **Property 23: Content-Disposition seguro**
    - Gerar filenames Unicode, reservados e com CR/LF, validando equivalência ou rejeição segura.
    - **Validates: Requirements 8.9**

  - [ ] 7.8 Escrever o property test de cancelamento HTTP
    - **Property 24: Propagação de cancelamento HTTP**
    - Cancelar em cada stage, verificar identidade do token e ausência de sucesso.
    - **Validates: Requirements 8.16, 8.17, 12.16**

- [ ] 8. Criar documentação técnica e samples executáveis
  - [ ] 8.1 Criar README e CHANGELOG iniciais de cada Class Library
    - Documentar finalidade, instalação e conteúdo específico de Abstractions, Core, QuestPdf e AspNetCore.
    - Incluir licença QuestPDF, link HTTPS oficial e exemplos para cada modalidade suportada sem recomendação jurídica.
    - Criar exatamente um changelog por pacote, com `Unreleased` e categorias permitidas.
    - _Requirements: 9.9, 9.10, 9.11, 9.12, 11.1, 11.2, 11.3, 11.4, 13.4, 13.5, 13.6_

  - [ ] 8.2 Implementar geração e validação da API Reference
    - Configurar DocFX fixado para consumir os XML/assemblies do mesmo build e exibir a mesma versão do pacote.
    - Implementar analyzer de XML docs para summary, param, returns, exception e cancelamento.
    - _Requirements: 9.1, 9.2, 9.3, 9.4, 9.5, 9.6, 9.13, 9.14_

  - [ ] 8.3 Criar matriz de compatibilidade e catálogo de erros
    - Registrar .NET 10 como versão mínima inicial e `net10.0` como Target Framework inicial dos quatro pacotes publicáveis.
    - Registrar ASP.NET Core 10 como versão mínima do AspNetCore_Package e a faixa inicial `[10.0.0,11.0.0)`, coerente com sua única `FrameworkReference` para `Microsoft.AspNetCore.App`.
    - Documentar códigos, stages, dados públicos permitidos e regras de compatibilidade/depreciação.
    - _Requirements: 1.22, 1.23, 10.8, 10.9, 10.10, 10.19, 10.20, 3.10, 3.11, 3.12, 3.13_

  - [x] 8.4 Implementar o Samples_Project end-to-end em ASP.NET Core 10
    - Feito (ampliado na task 18): endpoints de bytes, stream, themed, localized e catalog (todos os tipos de bloco + asset local real `assets/logo.png`), além dos ramos de falha 400/404/422/499. Duas definições registradas e selecionadas por `ReportIdentifier`; tema extra via `ThemeRegistry`. Verificado em execução; README com índice de endpoints.
    - Registrar uma definição e fornecer cenários executáveis de bytes, stream, layout/theme, fallback e asset local autorizado em `net10.0`.
    - Expor endpoint ASP.NET Core 10 que recebe uma request registrada e responde `application/pdf` usando o shared framework `Microsoft.AspNetCore.App`.
    - Manter toda lógica de biblioteca fora do projeto Samples.
    - _Requirements: 1.20, 1.21, 1.22, 1.23, 9.15, 9.16, 9.17, 9.18, 9.19, 9.20, 10.20_

  - [ ] 8.5 Automatizar validação dos samples e snippets
    - Compilar snippets extraídos dos READMEs e executar todos os cenários automatizáveis em Release.
    - Falhar quando mudança de comportamento não atualizar README, API ou sample mapeado.
    - _Requirements: 9.21, 9.22, 9.23_

  - [ ] 8.6 Escrever o property test de cobertura XML
    - **Property 25: Cobertura da XML Documentation**
    - Refletir toda Public_API e verificar documentação aplicável a tipos, membros, parâmetros, retornos e cancelamento.
    - **Validates: Requirements 9.1, 9.2, 9.3, 9.4, 9.5, 9.6**

  - [ ] 8.7 Escrever o property test de coerência da API Reference
    - **Property 26: Versão coerente da referência de API**
    - Relacionar cada referência gerada ao XML, assembly e manifest da mesma versão.
    - **Validates: Requirements 9.13, 9.14**

- [ ] 9. Implementar governança de versões, commits e changelogs
  - [ ] 9.1 Configurar Central Package Management e restores bloqueados para .NET 10
    - Criar `Directory.Packages.props` com versões exatas compatíveis com `net10.0` e habilitar Central Package Management.
    - Versionar `packages.lock.json` por projeto e exigir restore locked com o SDK .NET 10 fixado em CI.
    - Separar versões exatas de build das faixas publicadas e não modelar `Microsoft.AspNetCore.App` como pacote runtime.
    - _Requirements: 1.22, 1.23, 10.19, 10.20, 14.5, 14.6, 14.7, 14.8, 14.9, 14.13_

  - [ ] 9.2 Implementar fonte de versões independentes e tags por pacote
    - Criar `eng/versions.json`, injetar `PackageVersion` por `PackageId` e resolver baseline/tag independente.
    - Impedir versão global acidental e exigir decisão bootstrap na primeira release.
    - _Requirements: 10.1, 10.2, 10.3, 10.4, 10.16_

  - [ ] 9.3 Implementar validador de Conventional Commits e escopos
    - Analisar type, scopes ordenados, descrição, `!`, footer breaking, merge envelopes e revert.
    - Confrontar scopes com paths alterados e rejeitar mensagem ou escopo incompatível.
    - _Requirements: 10.11, 10.12, 10.13, 10.14, 10.15_

  - [ ] 9.4 Implementar detecção de pacotes afetados
    - Criar `eng/package-paths.json` e calcular pacotes por tags próprias, paths, arquivos compartilhados, dependências e fixed point.
    - Emitir `affected-packages.json` com paths, SHAs e justificativas, sem confiar somente no scope do commit.
    - _Requirements: 10.5, 10.6, 10.7, 10.16, 14.21_

  - [ ] 9.5 Implementar classificação SemVer e validação de Public_API
    - Comparar pacote candidato com baseline e classificar diff incompatível, API opcional e mudança interna.
    - Classificar atualização interna do QuestPDF sem alteração observável de API ou comportamento como compatível no changelog do adapter.
    - Combinar API diff, commits, dependências, docs e decisões; exigir bump exato por pacote.
    - Bloquear under-bump e over-bump sem decisão documentada.
    - _Requirements: 2.11, 2.12, 2.13, 4.16, 10.5, 10.6, 10.7, 10.16, 10.17, 10.18, 12.14, 12.15_

  - [ ] 9.6 Implementar validador de changelogs por Class Library
    - Relacionar cada commit pertinente a exatamente uma entrada no changelog de cada pacote afetado e a nenhum não afetado.
    - Validar SHA existente, versão, data ISO, categoria, escopo local e instruções de migração para breaking changes.
    - _Requirements: 11.5, 11.6, 11.7, 11.8, 11.9, 11.10, 11.11, 11.12, 11.13, 11.14, 11.15_

  - [ ] 9.7 Escrever testes com repositórios Git temporários
    - Cobrir commit inválido, multi-scope, merge, revert, breaking marcado/não marcado, tags independentes, paths compartilhados, under-bump e over-bump.
    - Cobrir changelog ausente, órfão, SHA inexistente, impacto cruzado e migração ausente.
    - _Requirements: 10.11, 10.12, 10.13, 10.14, 10.15, 10.16, 10.17, 10.18, 11.12, 11.13, 11.14, 11.15, 12.14, 12.15_

  - [ ] 9.8 Escrever o property test de Conventional Commit
    - **Property 27: Gramática de Conventional Commit**
    - Gerar mensagens válidas/inválidas e confrontar a aceitação com a gramática definida.
    - **Validates: Requirements 10.11, 10.12, 10.13, 10.14, 10.15**

  - [ ] 9.9 Escrever o property test de classificação SemVer
    - **Property 28: Classificação SemVer exata por pacote**
    - Gerar mudanças e decisões por pacote, verificando impacto máximo, isolamento e bump exato.
    - **Validates: Requirements 2.11, 2.12, 2.13, 10.5, 10.6, 10.7, 10.16, 10.17, 10.18, 12.14, 12.15**

  - [ ] 9.10 Escrever o property test de isolamento dos changelogs
    - **Property 29: Bijeção e isolamento dos changelogs**
    - Gerar históricos multi-package e entries para verificar completude, ausência de órfãos e escopo correto.
    - **Validates: Requirements 11.5, 11.6, 11.7, 11.8, 11.9, 11.10, 11.11, 11.12, 11.13, 11.14, 11.15**

- [ ] 10. Implementar licenciamento, manifests e empacotamento reproduzível
  - [ ] 10.1 Implementar inventário de dependências, política SPDX e notices
    - Gerar inventário de dependências diretas/transitivas por pacote com licença e obrigação de aviso.
    - Validar allowlist/decisões, bloquear licença ausente/incompatível e verificar bijeção dependência↔notice.
    - Projetar somente notices pertinentes para cada pacote.
    - _Requirements: 13.3, 13.7, 13.8, 13.9, 13.10, 13.11, 13.12, 13.13, 13.14_

  - [ ] 10.2 Configurar manifests dos quatro pacotes NuGet
    - Definir PackageId, versão, descrição, autores, MIT, repositório HTTPS, commit, README, changelog, XML e symbols.
    - Gerar ranges publicados com lower bound validado e próxima major exclusiva, incluindo QuestPDF e dependências internas da Report_Library.
    - Representar o contrato ASP.NET Core por `targetFramework=net10.0`, exatamente uma `FrameworkReference` para `Microsoft.AspNetCore.App` e metadata de compatibilidade `[10.0.0,11.0.0)`, sem distribuir assemblies do shared framework como dependências runtime.
    - Incluir DLL, XML, README, CHANGELOG, LICENSE e notices pertinentes.
    - _Requirements: 1.22, 1.23, 10.19, 10.20, 13.3, 14.1, 14.2, 14.3, 14.4, 14.5, 14.6, 14.7, 14.8, 14.9, 14.10, 14.11_

  - [ ] 10.3 Configurar Source Link e symbol packages portáveis
    - Habilitar repository metadata, embedded sources quando necessário, PDB portátil e `.snupkg`.
    - Verificar que PDB, Source Link e commit correspondem ao `.nupkg` da mesma versão.
    - _Requirements: 14.1, 14.2, 14.3, 14.4, 14.12, 14.19_

  - [ ] 10.4 Implementar inspector pós-pack
    - Abrir nupkg/snupkg e validar nuspec, ranges, conteúdo, manifests, assemblies, documentação, licença e símbolos.
    - Verificar `net10.0`, exatamente uma `FrameworkReference` `Microsoft.AspNetCore.App` no AspNetCore_Package e metadata ASP.NET Core `[10.0.0,11.0.0)` coerente.
    - Reexecutar a pureza de metadata e package validation contra o baseline antes de publicação.
    - _Requirements: 1.22, 1.23, 2.6, 2.7, 2.8, 10.19, 10.20, 14.9, 14.10, 14.11, 14.12, 14.16, 14.17_

  - [ ] 10.5 Implementar verificação de builds reproduzíveis
    - Executar duas builds limpas com entradas fixas e comparar SHA-256 de nupkg/snupkg sem reempacotar.
    - Produzir diagnóstico por zip entry/hash em divergência e bloquear publicação.
    - _Requirements: 14.18, 14.19, 14.22_

  - [ ] 10.6 Escrever testes de packaging, licenças e reprodutibilidade
    - Cobrir manifests/ranges inválidos, README/XML/changelog ausente, PDB/Source Link divergente e package já existente.
    - Cobrir licença permitida/desconhecida/proibida, notice obrigatório/órfão e divergência determinística induzida.
    - _Requirements: 13.9, 13.10, 13.11, 13.12, 13.13, 13.14, 14.10, 14.11, 14.12, 14.18, 14.19, 14.20_

  - [ ] 10.7 Escrever o property test de licença e notices
    - **Property 30: Coerência de licença e avisos**
    - Gerar grafos restaurados, policies, decisões e notices e comparar com o modelo de conformidade.
    - **Validates: Requirements 13.3, 13.7, 13.8, 13.9, 13.10, 13.11, 13.12, 13.13, 13.14**

  - [ ] 10.8 Escrever o property test de integridade do package manifest
    - **Property 31: Integridade do package manifest**
    - Gerar manifests e conteúdos de pacote, verificando ranges, metadata, docs, símbolos e origem.
    - **Validates: Requirements 14.5, 14.6, 14.7, 14.8, 14.9, 14.10, 14.11, 14.12**

  - [ ] 10.9 Escrever o property test de sanitização de falhas e diagnostics
    - **Property 20: Falhas e diagnostics não vazam dados**
    - Injetar canários em bytes, paths, credenciais, Authorization e query e verificar erro, log e artifact.
    - **Validates: Requirements 7.13, 7.14, 7.15, 14.24**

- [ ] 11. Consolidar a suíte automatizada e seus gates
  - [ ] 11.1 Configurar xUnit, FsCheck e execução reproduzível em .NET 10
    - Fixar versões compatíveis com `net10.0` e configurar cada property com no mínimo 100 casos, seed reproduzível, generators e shrinkers que preservem a classe do ataque.
    - Exigir anotação de feature/property e impedir property declarada sem execução, incluindo a Property 33 de baseline de plataforma.
    - _Requirements: 1.22, 1.23, 10.19, 10.20, 12.1, 12.2, 12.5, 12.18_

  - [ ] 11.2 Integrar suites obrigatórias ao gate de qualidade
    - Agregar unit, property, architecture, renderer, assets, ASP.NET Core, isolation, API compatibility, packaging, release, license e samples.
    - Impedir pack/push quando qualquer suite obrigatória falhar e executar variações de filesystem em Linux e Windows.
    - _Requirements: 12.1, 12.2, 12.3, 12.4, 12.5, 12.6, 12.7, 12.8, 12.9, 12.10, 12.11, 12.12, 12.13, 12.14, 12.15, 12.16, 12.17, 12.18_

- [ ] 12. Checkpoint - Validar biblioteca e pacotes localmente com .NET 10
  - Executar restore locked com o SDK .NET 10 do `global.json`, build Release `net10.0`, toda a suíte obrigatória, geração de docs e dry-run de pack; assegurar que tudo passe e perguntar ao usuário se surgirem dúvidas.
  - Verificar que `IATec.Report.Framework` (net481) compila limpo e fornece polyfills/Guard/ImmutableSet para compatibilidade.

- [ ] 13. Implementar Azure Pipelines e publicação seletiva
  - [ ] 13.1 Implementar pipeline de Pull Request para .NET 10
    - Fazer checkout com histórico/tags, adquirir o SDK .NET 10 e ferramentas fixos pelo `global.json`, validar commits/paths, restaurar locked, compilar todos os projetos em Release `net10.0` e executar todas as suites.
    - Validar exatamente uma `FrameworkReference` `Microsoft.AspNetCore.App` no AspNetCore_Package e a baseline ASP.NET Core 10 antes de testes e pack.
    - Executar validações de API, SemVer, changelog, licença, manifests e dry-run de release sem push.
    - _Requirements: 1.22, 1.23, 10.15, 10.17, 10.18, 10.19, 10.20, 11.12, 12.18, 14.13, 14.14, 14.15, 14.16_

  - [ ] 13.2 Implementar pipeline de release canônica em .NET 10
    - Empacotar somente o conjunto afetado com o SDK fixado e `net10.0`, inspecionar artifacts e executar a segunda build limpa para comparação.
    - Revalidar a `FrameworkReference` `Microsoft.AspNetCore.App` e a metadata ASP.NET Core 10 nos pacotes afetados.
    - Consultar todos os IDs/versões no feed antes do primeiro upload e bloquear republicação.
    - Promover os mesmos artifacts validados, sem recompilar antes do push.
    - _Requirements: 1.22, 1.23, 10.19, 10.20, 14.17, 14.18, 14.19, 14.20, 14.21_

  - [ ] 13.3 Implementar publicação seletiva e ordenada
    - Consumir `affected-packages.json`, publicar nupkg/snupkg em ordem de dependência e nunca enviar pacote não pertinente.
    - Gerar API reference versionada somente após sucesso e tratar retry sem overwrite.
    - _Requirements: 9.13, 9.14, 14.1, 14.2, 14.3, 14.4, 14.21_

  - [ ] 13.4 Implementar diagnostics sanitizados e retenção de falhas
    - Coletar logs, TRX, diffs de API, manifests, inventário, inspeção e hashes sem segredos.
    - Executar redaction/canary scan antes de upload e aplicar retention lease mínima de 30 dias em falha.
    - Garantir que nenhuma falha publique pacote.
    - _Requirements: 14.22, 14.23, 14.24_

  - [ ] 13.5 Criar testes automatizados dos scripts e templates de pipeline
    - Simular release verde, suite falha, package existente, conjunto multi-package, publicação parcial e diagnostic com canário.
    - Verificar ordem dos gates, ausência de push antecipado, seleção exata e retenção configurada.
    - _Requirements: 12.18, 14.17, 14.20, 14.21, 14.22, 14.23, 14.24_

  - [ ] 13.6 Escrever o property test de publicação seletiva
    - **Property 32: Publicação seletiva**
    - Gerar diffs, tags e mapas de paths e comparar o conjunto criado/inspecionado/enviado com o fixed point esperado.
    - **Validates: Requirements 14.17, 14.21**

- [ ] 14. Implementar a política stable-only e a baseline de engenharia do Requirement 15
  - [ ] 14.1 Implementar seleção da maior versão estável compatível no Bootstrap
    - Criar o seletor versionado para SDK, pacote NuGet e dotnet tool, consultar somente as fontes configuradas, ordenar candidatas estáveis por SemVer decrescente e selecionar a primeira que passar restore locked, build Release, testes obrigatórios, Analyzer_Set, `dotnet format --verify-no-changes` e compatibilidade de API.
    - Fixar no `global.json` uma versão completa e exata do SDK .NET major 10 com `rollForward: disable` e `allowPrerelease: false`; rejeitar canal, alias, wildcard, range ou propriedade dinâmica.
    - Se nenhuma candidata estável for compatível, preservar byte a byte as versões e lockfiles vigentes e falhar sem recorrer a pre-release.
    - _Requirements: 15.1, 15.2, 15.3, 15.4, 15.8, 15.9, 15.12, 15.29_

  - [ ] 14.2 Implementar stable-policy para NuGet, dotnet tools, CPM e lockfiles
    - Validar antes de restore, build ou execução de tool todas as versões diretas do `Directory.Packages.props`, todos os nós transitivos de cada `packages.lock.json` e cada versão do `.config/dotnet-tools.json`.
    - Rejeitar, sem distinção de maiúsculas/minúsculas, `preview`, `alpha`, `beta`, `rc`, `nightly`, `canary`, `dev`, qualquer sufixo SemVer pre-release e qualquer versão que a fonte classifique como não estável.
    - Rejeitar versões floating, curingas, intervalos, aliases, canais e propriedades indeterminadas; exigir versões exatas no CPM e no tool manifest.
    - Versionar lockfiles diretos e transitivos e permitir regeneração somente na worktree controlada do seletor; em PR e release executar exclusivamente restore em modo bloqueado e falhar diante de ausência, drift ou tentativa de regeneração.
    - _Requirements: 15.4, 15.5, 15.6, 15.7, 15.8, 15.10, 15.11, 15.12, 15.29_

  - [ ] 14.3 Implementar automação e validação do Update Pull Request
    - Criar schema e gerador para `eng/update-evidence/<update-id>.json` com componente, versão atual/proposta, data UTC, fontes e candidatas, resultados por gate, hashes dos pins/lockfiles, SHA final e referências dos runs.
    - Validar que a evidência corresponde ao mesmo commit, versões e lockfiles finais e foi produzida após a seleção; bloquear integração quando estiver ausente, incompleta, stale ou divergente.
    - Reexecutar restore locked, build Release, testes, Analyzer_Set, format e compatibilidade sobre o SHA final do Update Pull Request.
    - _Requirements: 15.3, 15.13, 15.14_

  - [ ] 14.4 Implementar implantação de produção separada e sujeita a aprovação
    - Separar a automação de update/release da etapa de produção, sem credenciais de produção no pipeline de Update Pull Request.
    - Configurar o estágio ou pipeline de produção para consumir exatamente o commit e os hashes aprovados e exigir aprovação manual explícita por ambiente protegido antes de promover os artifacts.
    - Adicionar validações automatizadas que bloqueiem produção sem aprovação válida ou com SHA/hash diferente, sem invalidar o pacote já verificado.
    - _Requirements: 15.15_

  - [ ] 14.5 Implementar baseline estática uniforme nos seis projetos
    - Criar `.editorconfig` raiz com formatação e severidades versionadas e configurar `Directory.Build.props/targets` para habilitar Nullable Reference Types, XML docs, o mesmo Analyzer_Set com versões exatas e warnings como errors nos seis projetos.
    - Implementar verificação das propriedades MSBuild efetivas e rejeitar divergência de analyzer, `NoWarn`, `WarningsNotAsErrors`, severidade global `none/silent`, flags de bypass ou outras exclusões globais.
    - Executar `dotnet format --verify-no-changes --no-restore` antes do build/pack e falhar em qualquer divergência.
    - Rejeitar APIs com `[Obsolete]` e manter `BannedSymbols.txt` versionado para APIs oficialmente obsoletas sem atributo, com fixtures que provem cada bloqueio.
    - _Requirements: 15.16, 15.17, 15.18, 15.19, 15.20_

  - [ ] 14.6 Implementar fronteiras públicas assíncronas e canceláveis
    - Criar catálogo versionado das operações públicas que fazem I/O ou espera e verificar por metadata que cada uma é assíncrona, usa retorno assíncrono apropriado e recebe `CancellationToken` como último parâmetro.
    - Propagar exatamente o token recebido por pipeline, localization, assets, renderer e HTTP, observando cancelamento entre chunks e etapas sem convertê-lo em sucesso.
    - Adicionar spies e fixtures mutantes que detectem APIs bloqueantes, token ausente, omitido ou substituído e comprovem ausência de `ReportResult.Success` após cancelamento.
    - _Requirements: 15.21, 15.22, 15.23_

  - [ ] 14.7 Implementar regras automatizadas de arquitetura e SOLID
    - Ampliar o teste de arquitetura para rejeitar ciclos e qualquer dependência fora da allowlist dos seis projetos.
    - Criar `eng/architecture-rules.json` com regras objetivas e versionadas de dependência de abstrações, ausência de service locator, isolamento de adapters, pureza da Public_API e limites automatizáveis de acoplamento, complexidade e coesão.
    - Integrar todas as regras suportadas ao Analyzer_Set e criar uma fixture mutante para cada violação catalogada, sem afirmar validação de aspectos subjetivos não automatizáveis.
    - _Requirements: 15.24, 15.25_

  - [ ] 14.8 Implementar secure defaults e validação antes do efeito
    - Fazer a factory de opções produzir Remote Assets desabilitados, limite local de 10 MiB, timeout remoto de 30 segundos, máximo de cinco redirects e comportamento fail-closed antes de qualquer override.
    - Validar conjuntamente identifier, root/base, host/esquema/porta, redirect, formato e limite antes do primeiro filesystem open, DNS/HTTP send, leitura de body ou chamada ao renderer.
    - Criar testes adversariais com combinações mistas de identidade válida e entrada divergente/hostil, usando spies para exigir zero I/O quando qualquer validação de segurança falhar.
    - _Requirements: 15.26, 15.27_

  - [ ] 14.9 Implementar o gate de completude entre mudança, teste e documentação
    - Criar `change-completeness` para classificar pelo diff alterações de comportamento observável, Public_API, configuração e procedimentos de update.
    - Exigir na mesma mudança teste automatizado vinculado ao requirement/property e atualização de todos os artefatos afetados entre XML Documentation, Package README, API Reference e Samples.
    - Rejeitar documentação parcial, teste sem vínculo, baseline removido ou afrouxado e classificação manual “interna” incompatível com o impacto detectado.
    - _Requirements: 15.28_

  - [ ] 14.10 Escrever testes de integração da política stable-only e da governança de updates
    - Cobrir cada marcador e casing de pre-release no SDK, dependência NuGet direta/transitiva em múltiplas profundidades e dotnet tool; cobrir floating, lockfile ausente/adulterado e prova de zero restore/build/tool execution após falha prévia.
    - Cobrir seleção com a maior estável incompatível, fallback para a próxima estável compatível, ausência de candidata, preservação do estado vigente, evidência de update ausente/stale/divergente e produção sem aprovação ou com hashes divergentes.
    - Cobrir overrides de nullable/analyzers/warnings, `Obsolete`, formatação, APIs síncronas de I/O, token substituído, ciclos, regras SOLID, secure defaults e mudanças sem teste/documentação completa.
    - _Requirements: 15.1, 15.2, 15.3, 15.4, 15.5, 15.6, 15.7, 15.8, 15.9, 15.10, 15.11, 15.12, 15.13, 15.14, 15.15, 15.16, 15.17, 15.18, 15.19, 15.20, 15.21, 15.22, 15.23, 15.24, 15.25, 15.26, 15.27, 15.28, 15.29_

  - [ ] 14.11 Escrever o property test da política stable-only, exata e monotônica
    - **Property 34: Política stable-only, exata e monotônica**
    - Gerar catálogos de SDK, pacotes e tools, metadata de estabilidade, versões vigentes e resultados de gates; verificar maior candidata estável compatível, persistência exata, rejeição de floating/pre-release e preservação do estado quando não houver candidata.
    - **Validates: Requirements 15.1, 15.2, 15.4, 15.8, 15.9, 15.10, 15.11, 15.12, 15.29**

  - [ ] 14.12 Escrever o property test de compatibilidade por todos os gates
    - **Property 35: Compatibilidade exige todos os gates**
    - Gerar combinações de restore locked, build Release, testes, Analyzer_Set, Code Formatting e API compatibility e aceitar a candidata somente quando todos forem sucesso para o mesmo SHA, versão e lockfiles.
    - **Validates: Requirements 15.3, 15.14**

  - [ ] 14.13 Escrever o property test da fronteira pública assíncrona e cancelável
    - **Property 36: Fronteira pública assíncrona e cancelável**
    - Gerar assinaturas de operações de I/O e cadeias canceláveis, verificando API assíncrona, token como último parâmetro, propagação por identidade e ausência de sucesso após cancelamento.
    - **Validates: Requirements 15.21, 15.22, 15.23**

  - [ ] 14.14 Escrever o property test da baseline de engenharia uniforme
    - **Property 37: Baseline de engenharia uniforme**
    - Gerar configurações efetivas e fixtures para os seis projetos e aceitar somente nullable habilitado, Analyzer_Set idêntico/versionado, formato íntegro, zero warning/supressão global, zero Obsolete API e conformidade com todas as regras SOLID automatizáveis.
    - **Validates: Requirements 15.16, 15.17, 15.18, 15.19, 15.20, 15.25**

  - [ ] 14.15 Escrever o property test de secure defaults e falha antes do efeito
    - **Property 38: Secure defaults e falha antes do efeito**
    - Gerar configurações iniciais/overrides e combinações hostis, verificando defaults 10 MiB/30 s/5 redirects/remoto desabilitado e zero filesystem, DNS, HTTP, leitura ou renderer após falha de segurança.
    - **Validates: Requirements 15.26, 15.27**

  - [ ] 14.16 Escrever o property test de atomicidade entre mudança, teste e documentação
    - **Property 39: Atomicidade entre mudança, teste e documentação**
    - Gerar diffs e mapas de impacto, aceitando somente mudanças que contenham testes vinculados e todos os artefatos XML Documentation, Package README, API Reference e Samples afetados.
    - **Validates: Requirements 15.28**

- [x] 15. Deixar todo o código em inglês
  - [x] 15.1 Traduzir para inglês tudo que está em português no código
    - Objetivo simples: todo o código em inglês. Isto NÃO envolve nenhum mecanismo de i18n/localização nem "opções de tradução" — é apenas reescrever em inglês o texto que hoje está em português.
    - Traduzir para inglês, nos seis projetos (`Abstractions`, `Core`, `QuestPdf`, `AspNetCore`, `Tests`, `Samples`):
      - Todos os comentários e a XML documentation (`<summary>`, `<param>`, `<returns>`, `<exception>`, etc.).
      - As justificativas de pragmas (`#pragma warning disable ... // ...`).
      - **As mensagens de erro** (ex.: `ReportError`/`PipelineStageError`/`ValidationError` `Message`, `QuestPdfConfigurationError.Message`, títulos/detalhes de Problem Details, mensagens de startup) — traduzir o texto para inglês diretamente, sem criar camadas de tradução.
      - Nomes de parâmetros/variáveis/métodos/tipos que estejam em português.
    - **Manter estáveis os códigos de erro (`Code`) e as chaves de `Details`** (são contrato), traduzindo apenas o texto legível (`Message`). Registrar no changelog do pacote afetado a mudança de idioma das mensagens observáveis.
    - Não alterar nomes de arquivos/áreas que o teste de arquitetura valida nem a semântica pública; renomear identificadores apenas quando seguro (preferir rename com atualização de referências).
    - Garantir ao final: build Release `net10.0` com 0 warnings e todos os testes verdes; nenhuma string em português remanescente no código (varredura por acentuação/termos comuns).
    - _Requirements: 9.1, 9.2, 9.3, 9.4, 9.5, 9.6_

- [x] 16. Garantir um único tipo por arquivo
  - [x] 16.1 Separar múltiplos tipos em arquivos individuais
    - Para cada arquivo `.cs` dos seis projetos que declare mais de um tipo de topo (class/record/interface/enum/struct), extrair cada tipo adicional para seu próprio arquivo, nomeado exatamente como o tipo.
    - Casos conhecidos a dividir (verificar e ampliar durante a execução): `IAssetProvider.cs` (também declara `AssetResolution`/`AssetResolutionSuccess`/`AssetResolutionFailure`/`AssetContent`), `ILocalizationService.cs` (`LocalizationResult`/`LocalizationSuccess`/`LocalizationFailure`), `IReportRenderer.cs` (`RenderReceipt`/`ResolvedReportDocument`/`ResolvedMetadata`/`ResolvedBlock` e derivados/`ResolvedRenderOptions`), `IReportDefinition.cs` (interface genérica e não-genérica), `ReportResult.cs` (`ReportSuccess`/`ReportFailure`/`ReportResultExtensions`), `ReportContent.cs`, `ReportBlock.cs` (e todos os blocos), `ReportOutputTarget.cs`, `DefinitionResolution.cs`, `RegistrationResult.cs`, `OptionalSize.cs` (+ enum `SizeUnit`), `SpacingToken.cs` (+ `SpacingScale`), `TableColumn.cs` (+ `TableColumnAlignment`), `TableOptions.cs` (+ `TableHeaderRepeat`); no Core: `AssetPolicyOptions.cs` (`LocalAssetRoot`/`RemoteAssetPolicyOptions`/`RemoteAssetBase`/`AssetPolicyValidator`), `ReportGenerationPipeline.cs` (`NonDisposingWriteStream`); no QuestPdf: `QuestPdfLicenseValidator.cs` (`QuestPdfConfigurationError`), `QuestPdfReportRenderer.cs` (`ReportRenderException`); no AspNetCore: `ReportLibraryBuilder.cs` (`ReportDefinitionDescriptor`), `ReportStartupValidator.cs` (`ReportStartupException`).
    - Enums estreitamente acoplados a um value object podem permanecer no mesmo arquivo somente se houver decisão explícita; por padrão, extrair também os enums para arquivos próprios.
    - Preservar namespaces e `internal`/`public` originais; usar rename/move com atualização de referências para não quebrar o build.
    - Garantir ao final: build Release `net10.0` com 0 warnings e todos os testes verdes; nenhum arquivo com mais de um tipo de topo.
    - _Requirements: 1.2, 1.3, 1.4_

- [x] 17. Adotar construtores primários onde for seguro
  - [x] 17.1 Converter construtores em construtores primários quando aplicável
    - Converter para construtor primário (C# 12+) as classes/structs cujo construtor apenas recebe dependências/estado e as atribui a campos `readonly`/propriedades, sem lógica adicional além de guardas simples.
    - Alvos típicos: serviços e wrappers do `Core` e do `QuestPdf`/`AspNetCore` (ex.: `ReportGenerationPipeline`, `FileSystemAssetProvider`, `RemoteAssetProvider`, `DictionaryLocalizationService`, `NonDisposingWriteStream`, `ResolvedBlockRenderer`, `SharedLayoutDocument`, `QuestPdfReportRenderer`, `ThemeRegistry`, `ReportLibraryBuilder`, `ReportStartupValidator`).
    - Não converter quando o construtor executar validação não trivial, normalização, efeitos colaterais ou múltiplas sobrecargas que não mapeiam para um único construtor primário; nesses casos, manter o construtor explícito e justificar.
    - Manter `ArgumentNullException.ThrowIfNull` onde necessário — usar o parâmetro primário no corpo dos métodos; quando a guarda for obrigatória na construção, avaliar se o construtor primário ainda é adequado ou se o explícito deve permanecer.
    - Preservar records já existentes (que já usam parâmetros posicionais) e não alterar contratos públicos.
    - Garantir ao final: build Release `net10.0` com 0 warnings e todos os testes verdes.
    - _Requirements: 15.16, 15.25_

- [x] 18. Cobrir no Samples todas as possibilidades de implementação
  - [x] 18.1 Adicionar ao Samples um exemplo de cada capacidade da biblioteca
    - Garantir no `IATec.Shared.Net.Report.Samples` pelo menos um exemplo executável de cada possibilidade de uso, com um endpoint (ou cenário) dedicado para cada:
      - Byte_Output (gera PDF em memória e retorna 200 `application/pdf`).
      - Stream_Output (escreve direto no corpo da resposta).
      - Layout e Theme (uso explícito de `LayoutIdentifier`/`ThemeIdentifier`, incluindo um tema adicional via `ThemeRegistry`).
      - Localização com Fallback_Culture (cultura suportada que resolve e chave que cai no fallback).
      - Asset local autorizado (arquivo real de imagem sob a raiz configurada, usado em `ImageBlock`).
      - Cada tipo de bloco lógico: `TextBlock` (vários `TextRole`), `TableBlock`, `ImageBlock`, `StackBlock` e `PageBreakBlock` (relatório multipágina).
      - Cada ramo de falha mapeado para HTTP: validação (400), definição não encontrada (404), asset rejeitado (422), falha de renderização (500), e cancelamento antes do início da resposta.
      - Registro/uso de mais de uma definição de relatório e seleção por `ReportIdentifier`.
      - Configuração de licença QuestPDF e startup validation (incluindo demonstração de erro de configuração identificável).
    - Manter toda a lógica de biblioteca fora do Samples (o projeto apenas consome a API pública) e documentar no README do Samples como executar cada exemplo.
    - Garantir ao final: build Release `net10.0` com 0 warnings; executar os exemplos automatizáveis e confirmar os status/comportamentos esperados.
    - _Requirements: 9.15, 9.16, 9.17, 9.18, 9.19, 9.20, 9.21_

- [x] 19. Substituir exceptions tratáveis por FluentResults
  - [x] 19.1 Adicionar o pacote FluentResults e definir a convenção de erros
    - Adicionar `FluentResults` ao `Directory.Packages.props` com versão exata estável (ex.: `4.x` mais recente estável — confirmar no feed; respeitar a política stable-only, sem pre-release e sem floating). Referenciar o pacote onde o padrão `Result` for usado (no mínimo `Core`; avaliar expor via `Abstractions` se os contratos públicos passarem a retornar `Result`).
    - Definir e documentar a convenção: **`Exception` fica reservada apenas para erros não tratáveis / violações de programação** (ex.: `ArgumentNullException`/`ArgumentException` de guarda de pré-condição, `NotSupportedException` dos membros de `Stream` não suportados, `OperationCanceledException` de cancelamento cooperativo). **Todo erro de domínio tratável passa a ser representado por `Result`/`Result<T>`** com `IError` tipados (código estável + metadados), em vez de lançar exceção.
    - Criar tipos de erro FluentResults (implementando `IError`/`Error`) que carreguem o `Code` estável e os metadados hoje presentes em `PipelineStageError`/`ValidationError`/`QuestPdfConfigurationError`, preservando o contrato de códigos.
    - _Requirements: 2.1, 3.10, 3.11, 3.12, 3.13, 10.19, 15.4_

  - [x] 19.2 Migrar os resultados ad-hoc e os throws tratáveis para Result
    - Substituir os tipos de resultado próprios por `Result`/`Result<T>` onde representam sucesso/falha tratável, mantendo os códigos/stages estáveis: `ReportResult`/`ReportSuccess`/`ReportFailure`, `AssetResolution`/`AssetResolutionSuccess`/`AssetResolutionFailure`, `LocalizationResult`/`LocalizationSuccess`/`LocalizationFailure`, `DefinitionResolution` (+ variantes), `RegistrationResult` (+ variantes) e `AssetPolicyValidator.Validate`/`RequestValidator.Validate` (hoje `ImmutableArray<ValidationError>`).
    - Converter em `Result` os throws de erro tratável existentes: `QuestPdfReportRenderer` (hoje lança `ReportRenderException`, capturada e sanitizada pelo pipeline) → o renderer retorna `Result<RenderReceipt>` com erro `rendering.failed` sanitizado; `ReportStartupValidator` (hoje lança `ReportStartupException`) → retornar `Result` agregando os erros de configuração; `ResolvedBlockRenderer`/`ReportGenerationPipeline` `InvalidOperationException("Unknown block/result type")` → avaliar como erro de domínio (`Result`) ou, se for invariante impossível do código, manter como exceção de programação (decidir por caso e justificar).
    - `FileSystemAssetProvider` `InvalidDataException("Asset exceeds...")`: trocar o controle de fluxo por falha de `Result` (`asset.too_large`), sem usar exceção para fluxo esperado.
    - Ajustar a `IReportRenderer`, o pipeline e o mapeamento HTTP (`ReportResultHttpMapper`) para consumir `Result`, mantendo o mapeamento 200/400/404/422/500 e os códigos estáveis; o `ReportResultExtensions.Match` e os `_ => throw InvalidOperationException` de switch exaustivo devem ser revistos (switch exaustivo pode manter o default como invariante de programação).
    - Manter `OperationCanceledException` como mecanismo de cancelamento (não convertê-lo em `Result` de sucesso nem de falha silenciosa) e manter as guardas `ArgumentNullException.ThrowIfNull` como pré-condições.
    - Como isso altera a Public_API e textos observáveis: atualizar XML docs, READMEs e o changelog de cada pacote afetado (classificação SemVer apropriada), e preservar estáveis os `Code`/chaves de `Details`.
    - Garantir ao final: build Release `net10.0` com 0 warnings e todos os testes verdes; nenhum uso de `Exception` para erro tratável remanescente (varredura por `throw new`/`catch` revisada caso a caso).
    - _Requirements: 2.1, 2.11, 2.12, 2.13, 3.10, 3.11, 3.12, 3.13, 3.14, 4.14, 4.15, 8.7, 8.8, 8.9, 8.11, 8.12, 8.13, 8.14, 8.16, 8.17_

- [~] 20. Evoluir a tabela para células ricas (limitações descobertas no Samples)
  - [x] 20.1 Permitir célula de texto vazia na árvore lógica
    - Hoje `LocalizedText.FromString("")` lança `ArgumentException` porque `LocalizationKey.Create("")` rejeita string vazia; isso quebra tabelas com células legitimamente vazias (ocorreu no sample financeiro: coluna `Code` vazia em linhas de subtotal).
    - Permitir representar uma célula vazia sem exceção (ex.: `LocalizedText.Empty` ou aceitar texto literal vazio em `FromString`, mantendo a validação de `LocalizationKey` apenas quando houver chave de localização). Não converter string vazia em erro de fluxo.
    - Atualizar o sample `FinancialReportDefinition` para usar a célula vazia nativa (hoje usa o placeholder "—" como contorno).
    - _Requirements: 2.2, 3.1, 4.3_

  - [x] 20.2 Suportar estilo por célula e ênfase de linha
    - `ResolvedTableRow.Cells` hoje é `IReadOnlyList<string>` (texto puro), e `TableBlock` não aplica `TableOptions.Striped`. Introduzir um modelo de célula rico (ex.: `TableCell` com texto + alinhamento opcional + ênfase como negrito/cor de destaque + flag de célula de total/subtotal) preservando o caminho simples atual (uma sobrecarga que aceite `string`/`LocalizedText` continua válida).
    - Fazer o tradutor QuestPDF (`ResolvedBlockRenderer.RenderTable`) aplicar: ênfase por célula/linha (ex.: linha de total em negrito/com fundo), e o `Striped` de `TableOptions` (zebra striping) resolvido pelo tema.
    - Manter todos os tipos QuestPDF internos ao adapter e a API pública independente do renderer.
    - _Requirements: 4.3, 4.4, 4.7, 4.8, 4.9, 4.10_

  - [x] 20.3 Suportar cabeçalhos agrupados e merge de células (colspan/rowspan)
    - Confirmado na doc oficial do QuestPDF que `ColumnSpan`/`RowSpan` e posicionamento `.Row()/.Column()` (1-based) existem. O renderer foi reescrito para posicionamento explícito com um rastreador de ocupação de `RowSpan`; um bug (consumo de uma linha a mais no rastreador) foi encontrado e corrigido inspecionando o PDF renderizado. Verificado visualmente: merge de `RowSpan` (coluna "Team" cobrindo as linhas do grupo) e `ColumnSpan` (linha de nota) no sample `schedule`, e cabeçalho agrupado "Quarters" no sample `financial`.
    - Estender o modelo de tabela para: cabeçalhos em múltiplos níveis (grupos de colunas) e `ColumnSpan`/`RowSpan` por célula, mapeando para os recursos equivalentes do QuestPDF no tradutor.
    - Validar de forma determinística configurações inválidas (spans que estouram o número de colunas, grupos inconsistentes) retornando `Result` com erro tratável (sem exceção de fluxo), com código estável.
    - Atualizar o sample financeiro para demonstrar um cabeçalho agrupado (ex.: "Quarters" agrupando Q1–Q4) e uma linha de total com célula mesclada.
    - _Requirements: 4.3, 4.5, 4.6, 4.7_

  - [~] 20.4 Cobrir a tabela rica com testes e atualizar docs/CHANGELOG
    - Feito: XML docs e CHANGELOGs; SemVer major registrado; testes para célula vazia, off-by-one de `RowSpan`, range ocupado, grupo inválido, colisão, overflow e tabela sem colunas; smoke tests do renderer para todos os tamanhos padrão e SVG. A suíte possui 40 testes verdes. Os PDFs de spans e header multipágina foram gerados e inspecionados visualmente.
    - Falta: snapshot visual/semântico automatizado e multiplataforma do PDF (rastreado em 21.7); hoje a prova visual usa os artifacts gerados no macOS.
    - _Requirements: 4.5, 4.6, 4.7, 9.1, 9.2, 11.5, 12.13_

- [~] 21. Remapear a superfície oficial do QuestPDF e fechar lacunas
  - [x] 21.1 Criar uma matriz oficial, versionada e exaustiva de funcionalidades
    - Criado `docs/questpdf-feature-matrix.md`, confrontando o sitemap/documentação oficial atual com o XML da API do QuestPDF `2025.1.1` fixado no projeto. A matriz separa: suportado, parcial, não exposto, diferença de versão e integração externa/tooling; cobre page/document, layout, paginação, tabelas, texto/fontes, imagens/SVG/gráficos, navegação/acessibilidade, outputs/operações de PDF, composição/performance e Companion/diagnostics.
    - Fontes oficiais são links inline; conteúdo reescrito para conformidade. Baseline atual registrada também em `docs/compatibility-matrix.md` (`2025.1.1` no projeto versus `2026.9.1` estável na auditoria).

  - [x] 21.2 Corrigir opções públicas que estavam declaradas mas sem efeito
    - Corrigidos e verificados: `TableOptions.HasHeader`, `Bordered` e `HeaderRepeat`; todos os tamanhos padrão A0–A6/B0–B6/Letter/Legal/Executive; overrides de `DocumentMetadataOptions` e datas; `ImageBlock.Size` em point/cm/mm/inch; dispatch SVG; rejeição tipada de formatos/tamanhos incompatíveis; validação de colisão/overflow do grid de tabela.
    - Evidências: `/reports/financial/multipage` (4 páginas com ambos os níveis de header repetidos), `/reports/catalog/svg`, `/reports/invoice/landscape`, `/reports/schedule/bytes`; PDFs em `samples/_generated-pdfs/` e 40 testes verdes.

  - [ ] 21.3 Fechar lacunas P0 de corretude do contrato
    - Implementar exatamente (ou redesenhar/remover) as aproximações `ImageFit.Cover` e `ScaleDown`; adicionar dimensões tipadas para `PageSize.Custom`; substituir `TableColumn.Width` string por sizing tipado constant/relative; descobrir/validar chaves de localização e assets percorrendo o body; validar layout/theme (layout hoje ignorado, theme desconhecido faz fallback); sanitizar falha no `CopyToAsync`; integrar provider remoto ao DI; rejeitar seleção conflitante de licença no mesmo processo.
    - Fonte da lista e evidências: seção P0 de `docs/questpdf-feature-matrix.md`.

  - [ ] 21.4 Expor os recursos de relatório de maior valor (P1)
    - Projetar contratos renderer-neutral para margens/page color/header/footer configuráveis; rich text spans e paragraph styles; hyperlinks, lists, sections/TOC; row/inlined/multi-column/layers; EnsureSpace/ShowEntire/repeat/show-once/skip-once; font registration/fallback e RTL; table footer e blocos arbitrários em célula; outputs SVG/imagem quando houver requisito de produto.
    - Cada recurso deve ter API tipada, validação `Result`, teste focado, sample executável e PDF/imagem inspecionável.

  - [ ] 21.5 Planejar compliance, segurança e operações de PDF (P2)
    - Expor settings tipados seguros (compressão, qualidade, DPI, PDF/A). Planejar upgrade controlado do QuestPDF antes de PDF/UA/semantic tags/alt text/language, pois esses membros não existem em `2025.1.1`.
    - Se houver necessidade de merge/page selection/overlay/underlay/encryption/attachments/linearization, criar pacote opcional isolado para Document Operations, sem contaminar as abstrações do renderer ou vazar secrets/paths.

  - [ ] 21.6 Manter integrações avançadas opcionais (P3)
    - Documentar Companion/debug para mantenedores; avaliar dynamic components/lazy para relatórios muito grandes; oferecer charts/barcodes/maps/Skia como adapters opcionais que produzam SVG/raster autorizado, sem dependências obrigatórias no pacote base.

  - [ ] 21.7 Completar testes de regressão visual/semântica e snippets
    - Automatizar snapshots estruturais/visuais dos exemplos de spans, repeated headers, SVG/sizing, metadata, page options e falhas; compilar snippets dos READMEs; validar os PDFs multipágina em Linux e Windows além do macOS.

- [ ] 22. Final checkpoint - Validar todos os gates de release em .NET 10
  - Executar a pipeline local equivalente com o SDK .NET 10 fixado, em Release `net10.0`, incluindo stable-policy pré-restore, restore locked, format, analyzers, testes, docs, validação da `FrameworkReference` ASP.NET Core 10, package validation, inspeção, reprodutibilidade, evidências de update e dry-run seletivo; assegurar que tudo passe e perguntar ao usuário se surgirem dúvidas.

## Notes

- Todas as tarefas são obrigatórias porque implementam critérios de aceite, garantias de segurança ou gates de release; nenhuma foi marcada com `*`.
- Cada property-based test corresponde a exatamente uma das 39 propriedades do design e permanece próximo do componente ou gate que valida.
- Testes usam C#, xUnit e FsCheck, conforme definido no design técnico.
- As tarefas de pipeline fazem somente automação codificável; a aprovação humana e a publicação/deployment reais não são tarefas deste plano, mas a configuração codificada que as exige é validada automaticamente.
- Os checkpoints validam incrementos completos sem introduzir tarefas de aceite manual ou deploy.
- As tarefas 15 a 18 são de qualidade/refatoração solicitadas pelo usuário: deixar todo o código em inglês, incluindo as mensagens de erro, sem qualquer mecanismo de i18n/opções de tradução (15); um único tipo por arquivo (16); construtores primários onde for seguro (17); e cobertura de todas as possibilidades de implementação no Samples (18). Devem preservar a semântica pública e manter build Release `net10.0` sem warnings e todos os testes verdes; qualquer texto observável alterado (ex.: mensagens de erro) deve ser registrado no changelog do pacote afetado, mantendo estáveis os `Code`/chaves de contrato.
- A tarefa 20 (solicitada pelo usuário) evolui a tabela para células ricas, a partir de limitações descobertas ao gerar o sample de tabela complexa: célula de texto não pode ser vazia (`LocalizedText.FromString("")` lança exceção), cada célula é texto puro (sem estilo por célula), `TableOptions.Striped` não é aplicado, e não há cabeçalhos agrupados nem merge de células (colspan/rowspan). A tarefa deve preservar a API pública independente do renderer e usar `Result` para erros tratáveis.
- A tarefa 19 (solicitada pelo usuário) migra o tratamento de erros para o padrão Result com a biblioteca FluentResults: `Exception` passa a ser reservada a erros não tratáveis (guardas de pré-condição, `NotSupportedException`, cancelamento), e todo erro de domínio tratável é representado por `Result`/`Result<T>` com erros tipados que preservam os `Code`/metadados de contrato. Por tocar na Public_API e em textos observáveis, é uma mudança de contrato (classificar SemVer e atualizar docs/changelogs). Recomenda-se executar a 19 antes das tarefas 15–18, para que tradução, separação de tipos e construtores primários operem já sobre o formato pós-migração.

## Task Dependency Graph

```json
{
  "waves": [
    { "id": 0, "tasks": ["1.1"] },
    { "id": 1, "tasks": ["1.2", "1.3", "1.4"] },
    { "id": 2, "tasks": ["2.1", "2.2", "2.3", "9.1"] },
    { "id": 3, "tasks": ["2.4", "9.2", "11.1"] },
    { "id": 4, "tasks": ["1.5", "2.5", "2.7", "3.1", "3.2", "3.3", "4.1", "6.1", "9.3", "14.1"] },
    { "id": 5, "tasks": ["2.6", "3.4", "3.5", "4.2", "4.3", "6.2", "9.4", "14.2", "14.5"] },
    { "id": 6, "tasks": ["3.6", "3.7", "3.8", "4.4", "4.6", "6.3", "9.5", "14.7"] },
    { "id": 7, "tasks": ["4.5", "4.7", "4.8", "4.9", "5.1", "6.4", "9.6", "14.3", "14.6", "14.11"] },
    { "id": 8, "tasks": ["5.2", "5.6", "5.7", "5.8", "6.5", "9.7", "14.12", "14.13", "14.14"] },
    { "id": 9, "tasks": ["5.3", "5.9", "6.7", "6.8", "6.9", "7.1", "9.8", "9.9", "9.10"] },
    { "id": 10, "tasks": ["5.4", "5.5", "5.10", "6.6", "7.2", "8.1"] },
    { "id": 11, "tasks": ["6.10", "7.3", "8.2", "8.3", "10.1", "14.8"] },
    { "id": 12, "tasks": ["1.6", "7.4", "8.4", "8.6", "10.7", "14.15"] },
    { "id": 13, "tasks": ["7.5", "7.6", "7.7", "7.8", "8.7", "10.2"] },
    { "id": 14, "tasks": ["8.5", "10.3", "10.8"] },
    { "id": 15, "tasks": ["10.4", "10.9", "14.9"] },
    { "id": 16, "tasks": ["10.5", "14.16"] },
    { "id": 17, "tasks": ["10.6"] },
    { "id": 18, "tasks": ["11.2"] },
    { "id": 19, "tasks": ["13.1"] },
    { "id": 20, "tasks": ["13.4"] },
    { "id": 21, "tasks": ["13.2"] },
    { "id": 22, "tasks": ["13.3"] },
    { "id": 23, "tasks": ["13.5"] },
    { "id": 24, "tasks": ["13.6"] },
    { "id": 25, "tasks": ["14.4"] },
    { "id": 26, "tasks": ["14.10"] },
    { "id": 27, "tasks": ["19.1"] },
    { "id": 28, "tasks": ["19.2"] },
    { "id": 29, "tasks": ["15.1", "16.1", "17.1", "18.1"] },
    { "id": 30, "tasks": ["20.1"] },
    { "id": 31, "tasks": ["20.2"] },
    { "id": 32, "tasks": ["20.3"] },
    { "id": 33, "tasks": ["20.4"] },
    { "id": 34, "tasks": ["21.1"] },
    { "id": 35, "tasks": ["21.2"] },
    { "id": 36, "tasks": ["21.3"] },
    { "id": 37, "tasks": ["21.4", "21.5", "21.6"] },
    { "id": 38, "tasks": ["21.7"] }
  ]
}
```
