# Requirements Document

## Introduction

Este documento define os requisitos da `iatec-report-library`, uma nova biblioteca .NET 10 para geração de relatórios com QuestPDF. A solução preservará os conceitos relevantes do sistema Laravel atual — layout compartilhado, componentes reutilizáveis, localização, ativos e saídas em stream ou bytes — enquanto separa contratos, dados, orquestração, validação e renderização. QuestPDF ficará encapsulado em um adaptador, permitindo que consumidores utilizem a API pública sem depender diretamente do mecanismo de renderização.

## Glossary

- **Report_Library**: Conjunto versionado de projetos .NET que fornece contratos, geração, renderização, integração ASP.NET Core, testes e exemplos para relatórios.
- **Solution**: Arquivo e organização lógica que reúne todos os projetos da Report_Library.
- **Target_Framework**: Moniker de plataforma declarado por um projeto .NET; a baseline inicial da Solution é `net10.0`.
- **ASP.NET_Core_FrameworkReference**: Referência de framework `Microsoft.AspNetCore.App` que disponibiliza as APIs do ASP.NET Core 10 ao AspNetCore_Package.
- **Abstractions_Package**: Class Library `IATec.Shared.Net.Report.Abstractions`, responsável por modelos, requisições, resultados e interfaces públicas independentes de renderizador.
- **Core_Package**: Class Library `IATec.Shared.Net.Report.Core`, responsável por orquestração de geração, registro, validação, localização e acesso controlado a ativos.
- **QuestPdf_Adapter**: Class Library `IATec.Shared.Net.Report.QuestPdf`, responsável por documentos, componentes, temas, renderizadores e configuração específicos do QuestPDF.
- **AspNetCore_Package**: Class Library `IATec.Shared.Net.Report.AspNetCore`, responsável por registro de dependências e resultados HTTP para aplicações ASP.NET Core.
- **Tests_Project**: Projeto `IATec.Shared.Net.Report.Tests.NetCore`, responsável pela verificação automatizada da Report_Library.
- **Samples_Project**: Projeto `IATec.Shared.Net.Report.Samples`, responsável por exemplos executáveis de integração e uso.
- **Public_API**: Conjunto de tipos e membros públicos disponibilizados aos consumidores dos pacotes, incluindo assinaturas, tipos base, interfaces, parâmetros genéricos, restrições genéricas, atributos públicos, delegados, eventos, campos, propriedades, métodos e valores de retorno.
- **Report_Request**: Contrato que reúne identificador, dados, cultura, formato de saída e opções de uma solicitação de geração de relatório.
- **Report_Result**: Contrato que representa um único resultado de geração, incluindo estado, metadados, conteúdo produzido ou erros identificáveis.
- **Report_Definition**: Contrato que descreve dados e estrutura lógica de um relatório sem utilizar tipos específicos de QuestPDF.
- **Report_Identifier**: Texto estável de 1 a 128 caracteres que identifica uma Report_Definition no Report_Registry.
- **Generation_Pipeline**: Fluxo de orquestração que executa, nesta ordem, validação, resolução de definição, localização, resolução de Assets e renderização.
- **Pipeline_Stage_Error**: Erro identificável que informa a etapa da Generation_Pipeline, um código estável e uma mensagem sem tipos internos do renderizador.
- **Report_Registry**: Catálogo que associa Report_Identifiers às respectivas Report_Definitions.
- **Renderer**: Implementação que transforma uma Report_Definition validada em conteúdo PDF.
- **Shared_Layout**: Estrutura visual comum para cabeçalho, corpo, rodapé, paginação e informações institucionais.
- **Report_Component**: Elemento visual reutilizável dentro de documentos de relatório.
- **Theme**: Conjunto configurável de decisões visuais, incluindo tipografia, cores e espaçamento.
- **Localization_Service**: Contrato que resolve textos de relatório para uma cultura solicitada.
- **Supported_Culture**: Cultura explicitamente cadastrada para localização de relatórios.
- **Default_Culture**: Cultura utilizada quando a Report_Request não informa uma cultura.
- **Fallback_Culture**: Cultura consultada quando uma chave não existe na cultura inicialmente selecionada.
- **Asset**: Recurso binário ou textual utilizado na renderização, como imagem, logotipo ou fonte.
- **Asset_Identifier**: Identificador lógico relativo de 1 a 256 caracteres usado para solicitar um Asset sem expor caminho físico ou endereço remoto.
- **Asset_Provider**: Contrato que localiza e fornece Assets autorizados sem expor detalhes do sistema de arquivos.
- **Asset_Policy**: Regras de autorização, origem, tamanho, formato e acesso remoto aplicadas aos Assets.
- **Remote_Asset**: Asset obtido por HTTP ou HTTPS quando o acesso remoto estiver explicitamente habilitado.
- **Logical_Report_Content**: Dados, textos localizados, Assets, ordem dos elementos, paginação e propriedades visuais observáveis que compõem um relatório, independentemente do mecanismo de transporte.
- **Byte_Output**: Conteúdo integral de um relatório PDF representado como sequência de bytes.
- **Stream_Output**: Conteúdo integral de um relatório PDF escrito em um fluxo de dados fornecido pelo consumidor.
- **Startup_Validation**: Validação das opções obrigatórias durante a construção do provedor de serviços ou a inicialização da aplicação, antes de aceitar solicitações.
- **HTTP_Result**: Resultado ASP.NET Core que converte um Report_Result em resposta HTTP documentada.
- **XML_Documentation**: Comentários XML compilados para descrever tipos, membros, parâmetros, retornos e exceções da Public_API.
- **Package_README**: Documento de introdução, instalação e uso distribuído com uma Class Library.
- **API_Reference**: Documentação navegável gerada a partir da XML_Documentation da Public_API.
- **Semantic_Versioning**: Política SemVer no formato `MAJOR.MINOR.PATCH` para comunicar compatibilidade entre versões.
- **Conventional_Commit**: Mensagem de commit estruturada com tipo, escopo, descrição e indicação explícita de alteração incompatível.
- **Package_Changelog**: Histórico versionado exclusivo de uma Class Library, contendo somente alterações pertinentes ao respectivo pacote.
- **Compatibility_Matrix**: Registro das versões de .NET e ASP.NET Core suportadas por cada versão de pacote.
- **NuGet_Package**: Artefato `.nupkg` publicável que contém uma Class Library, metadados, documentação e licença.
- **Symbol_Package**: Artefato `.snupkg` correspondente a um NuGet_Package e contendo símbolos de depuração portáveis.
- **Package_Manifest**: Metadados de empacotamento NuGet, incluindo identificador, versão, descrição, autores, licença, repositório e dependências.
- **Release_Pipeline**: Processo automatizado que valida, compila, testa, empacota e publica NuGet_Packages.
- **Diagnostic_Artifact**: Log, relatório ou pacote produzido pela Release_Pipeline para explicar uma falha sem conter segredos.
- **QuestPDF_License_Configuration**: Configuração explícita da modalidade de licença QuestPDF adotada pelo consumidor.
- **End_To_End_Example**: Cenário executável do Samples_Project que registra uma definição, cria uma Report_Request, gera um PDF e entrega o resultado por ASP.NET Core.
- **Stable_Version**: Versão publicada como estável e cujo identificador não contém sufixo nem metadado de Pre_Release_Version.
- **Pre_Release_Version**: Versão identificada como preview, alpha, beta, release candidate (`rc`), nightly, canary, development build (`dev`) ou designação equivalente de pré-lançamento.
- **Bootstrap**: Processo inicial de seleção, configuração e bloqueio das versões do SDK, dependências NuGet e ferramentas .NET da Solution.
- **Planned_Update**: Alteração proposta das versões do SDK, dependências NuGet ou ferramentas .NET após o Bootstrap.
- **Exact_Version**: Identificador completo que resolve para uma única versão, sem curingas, intervalos ou seleção dinâmica.
- **Lockfile**: Arquivo versionado que registra as versões exatas e a resolução transitiva das dependências restauradas.
- **Floating_Range**: Declaração de versão que utiliza curingas, intervalos abertos ou identificadores dinâmicos para permitir resolução variável sem alteração do arquivo de origem.
- **Dotnet_Tool**: Ferramenta instalada pelo CLI .NET e declarada em manifesto versionado da Solution.
- **Obsolete_API**: API marcada pelo compilador ou por metadados com `ObsoleteAttribute`, ou sinalizada como obsoleta pela documentação oficial da respectiva tecnologia.
- **Nullable_Reference_Types**: Análise estática do compilador C# para nulabilidade de tipos de referência.
- **Analyzer_Set**: Conjunto versionado de analisadores estáticos executado durante a compilação da Solution.
- **Code_Formatting**: Regras versionadas de formatação verificadas automaticamente pelo CLI .NET.
- **Warnings_As_Errors**: Política de compilação que converte todos os avisos do compilador e do Analyzer_Set em erros.
- **Cancellable_Operation**: Operação assíncrona que aceita `CancellationToken` e pode observar uma solicitação de cancelamento.
- **SOLID_Principles**: Princípios de responsabilidade única, aberto-fechado, substituição de Liskov, segregação de interfaces e inversão de dependências.
- **Low_Coupling**: Estrutura em que dependências entre projetos e componentes seguem somente as direções autorizadas e não formam ciclos.
- **Secure_Defaults**: Configurações iniciais que negam acesso remoto, limitam recursos e encerram o processamento em estado seguro quando uma validação falha.
- **Update_Pull_Request**: Pull request que propõe um Planned_Update e registra as validações executadas antes de qualquer implantação.

## Requirements

### Requirement 1: Estrutura da solução e responsabilidades

**User Story:** Como mantenedor da biblioteca, quero uma solução dividida por responsabilidades, para que contratos, regras, renderização, integração, testes e exemplos evoluam com baixo acoplamento.

#### Acceptance Criteria

1. THE Solution SHALL conter exatamente os projetos `IATec.Shared.Net.Report.Abstractions`, `IATec.Shared.Net.Report.Core`, `IATec.Shared.Net.Report.QuestPdf`, `IATec.Shared.Net.Report.AspNetCore`, `IATec.Shared.Net.Report.Tests.NetCore` e `IATec.Shared.Net.Report.Samples`.
2. THE Abstractions_Package SHALL conter exatamente as áreas públicas Models, Requests, Results e Interfaces.
3. THE Core_Package SHALL conter exatamente as áreas funcionais Generation, Registry, Validation, Localization e Assets.
4. THE QuestPdf_Adapter SHALL conter exatamente as áreas Documents, Components, Themes, Renderers e Configuration.
5. THE AspNetCore_Package SHALL conter exatamente as áreas DependencyInjection e HttpResults.
6. THE Abstractions_Package SHALL limitar suas responsabilidades a contratos, modelos, requisições, resultados e interfaces independentes de implementação.
7. THE Core_Package SHALL limitar suas responsabilidades a orquestração, registro, validação, localização e aplicação da Asset_Policy.
8. THE QuestPdf_Adapter SHALL limitar suas responsabilidades à tradução de Report_Definitions para documentos QuestPDF e à configuração do renderizador QuestPDF.
9. THE AspNetCore_Package SHALL limitar suas responsabilidades ao registro de dependências e à conversão de Report_Results em HTTP_Results.
10. THE Tests_Project SHALL limitar suas responsabilidades à verificação automatizada dos quatro pacotes publicáveis e dos cenários do Samples_Project.
11. THE Samples_Project SHALL limitar suas responsabilidades a exemplos executáveis de consumo da Public_API.
12. THE Abstractions_Package SHALL possuir zero referências de projeto aos demais projetos da Solution.
13. THE Core_Package SHALL possuir uma referência de projeto ao Abstractions_Package.
14. THE Core_Package SHALL possuir zero referências de projeto ao QuestPdf_Adapter, ao AspNetCore_Package, ao Tests_Project e ao Samples_Project.
15. THE QuestPdf_Adapter SHALL possuir referências de projeto somente ao Abstractions_Package e ao Core_Package.
16. THE AspNetCore_Package SHALL possuir referências de projeto somente ao Abstractions_Package e ao Core_Package.
17. THE Tests_Project SHALL poder referenciar Abstractions_Package, Core_Package, QuestPdf_Adapter, AspNetCore_Package e Samples_Project.
18. THE Samples_Project SHALL poder referenciar Abstractions_Package, Core_Package, QuestPdf_Adapter e AspNetCore_Package.
19. WHEN a verificação de arquitetura inspecionar as referências de projeto, THE Solution SHALL rejeitar qualquer referência diferente das permissões definidas neste requisito.
20. THE Samples_Project SHALL fornecer um End_To_End_Example executável.
21. WHEN o End_To_End_Example for executado, THE Samples_Project SHALL produzir uma resposta `application/pdf` a partir de uma Report_Request registrada.
22. THE Solution SHALL configurar `net10.0` como o único Target_Framework de cada um dos seis projetos definidos no critério 1 deste requisito.
23. THE AspNetCore_Package SHALL integrar ASP.NET Core 10 por meio de exatamente uma ASP.NET_Core_FrameworkReference para `Microsoft.AspNetCore.App`.

### Requirement 2: Contratos públicos independentes do renderizador

**User Story:** Como consumidor da biblioteca, quero programar contra contratos estáveis, para que a aplicação não fique acoplada ao QuestPDF.

#### Acceptance Criteria

1. THE Abstractions_Package SHALL definir Report_Request, Report_Result, Report_Definition, Renderer, Report_Registry, Localization_Service e Asset_Provider como contratos independentes de implementação.
2. THE Public_API do Abstractions_Package SHALL utilizar somente tipos da plataforma .NET e tipos definidos pelo Abstractions_Package.
3. THE Public_API do Core_Package SHALL utilizar somente tipos da plataforma .NET e tipos definidos pelo Abstractions_Package ou pelo Core_Package.
4. THE Public_API do AspNetCore_Package SHALL utilizar somente tipos da plataforma .NET, do ASP.NET Core, do Abstractions_Package ou do Core_Package.
5. THE Public_API SHALL representar opções de relatório por modelos próprios da Report_Library.
6. WHEN a verificação de metadados inspecionar cada tipo base e interface da Public_API fora do QuestPdf_Adapter, THE Report_Library SHALL apresentar zero referências a assemblies, namespaces ou tipos QuestPDF.
7. WHEN uma verificação de metadados inspecionar cada assinatura, tipo genérico e restrição genérica da Public_API fora do QuestPdf_Adapter, THE Report_Library SHALL apresentar zero referências a assemblies, namespaces ou tipos QuestPDF.
8. WHEN uma verificação de metadados inspecionar cada atributo público, delegado, evento, campo e propriedade da Public_API fora do QuestPdf_Adapter, THE Report_Library SHALL apresentar zero referências a assemblies, namespaces ou tipos QuestPDF.
9. WHEN uma aplicação carregar Abstractions_Package e Core_Package sem disponibilizar o assembly QuestPDF, THE Report_Library SHALL concluir o carregamento dos dois pacotes sem erro de resolução de assembly.
10. WHEN uma aplicação executar a Generation_Pipeline com um Renderer alternativo sem disponibilizar o assembly QuestPDF, THE Report_Library SHALL produzir o Report_Result definido pelo Renderer alternativo.
11. WHEN uma alteração modificar uma assinatura existente da Public_API, THE Package_Changelog correspondente SHALL classificar a alteração como compatível ou incompatível.
12. WHEN uma alteração adicionar uma assinatura opcional à Public_API sem invalidar consumidores existentes, THE Package_Changelog correspondente SHALL classificar a alteração como compatível.
13. WHEN uma alteração remover, renomear ou alterar de modo incompatível uma assinatura da Public_API, THE Package_Changelog correspondente SHALL classificar a alteração como incompatível.

### Requirement 3: Separação entre dados, orquestração e renderização

**User Story:** Como desenvolvedor de relatórios, quero separar dados, fluxo de geração e composição visual, para que cada parte possa ser testada e substituída isoladamente.

#### Acceptance Criteria

1. THE Report_Definition SHALL representar dados e intenção estrutural sem executar renderização.
2. THE Generation_Pipeline SHALL executar a validação como primeira etapa.
3. WHEN a Report_Request for validada com sucesso, THE Generation_Pipeline SHALL resolver a Report_Definition como segunda etapa.
4. WHEN a Report_Definition for resolvida com sucesso, THE Generation_Pipeline SHALL resolver a localização como terceira etapa.
5. WHEN a localização for resolvida com sucesso, THE Generation_Pipeline SHALL resolver os Assets como quarta etapa.
6. WHEN todos os Assets forem resolvidos com sucesso, THE Generation_Pipeline SHALL invocar o Renderer como quinta etapa.
7. WHEN uma Report_Request válida identificar um Report_Identifier registrado, THE Generation_Pipeline SHALL resolver exatamente uma Report_Definition.
8. WHEN o Renderer concluir com sucesso, THE Generation_Pipeline SHALL retornar exatamente um Report_Result de sucesso.
9. IF a validação falhar, THEN THE Generation_Pipeline SHALL retornar exatamente um Report_Result com todos os erros de validação detectados.
10. IF a resolução da Report_Definition falhar, THEN THE Generation_Pipeline SHALL retornar exatamente um Report_Result com um Pipeline_Stage_Error da etapa de definição.
11. IF a resolução de localização falhar, THEN THE Generation_Pipeline SHALL retornar exatamente um Report_Result com um Pipeline_Stage_Error da etapa de localização.
12. IF a resolução de Assets falhar, THEN THE Generation_Pipeline SHALL retornar exatamente um Report_Result com um Pipeline_Stage_Error da etapa de Assets.
13. IF o Renderer falhar, THEN THE Generation_Pipeline SHALL retornar exatamente um Report_Result com um Pipeline_Stage_Error da etapa de renderização.
14. IF uma etapa da Generation_Pipeline falhar, THEN THE Generation_Pipeline SHALL encerrar o processamento antes de iniciar a etapa seguinte.
15. WHEN a Generation_Pipeline retornar um Report_Result de sucesso, THE Report_Result SHALL conter tipo de mídia `application/pdf`.
16. WHEN a Generation_Pipeline retornar um Report_Result de sucesso, THE Report_Result SHALL conter um nome de arquivo não vazio.
17. WHEN a Generation_Pipeline retornar um Report_Result de sucesso, THE Report_Result SHALL conter o conteúdo produzido no formato de saída solicitado.

### Requirement 4: Renderização QuestPDF encapsulada

**User Story:** Como mantenedor da biblioteca, quero encapsular QuestPDF em um adaptador, para que atualizações ou substituições do mecanismo não alterem os contratos de consumo.

#### Acceptance Criteria

1. THE QuestPdf_Adapter SHALL implementar o Renderer por meio do QuestPDF.
2. THE QuestPdf_Adapter SHALL converter Report_Definitions em documentos QuestPDF dentro do próprio assembly.
3. THE QuestPdf_Adapter SHALL manter todos os tipos QuestPDF fora da Public_API da Report_Library.
4. THE QuestPdf_Adapter SHALL fornecer implementações reutilizáveis de Shared_Layout, Report_Component e Theme.
5. THE Shared_Layout SHALL compor cabeçalho, corpo, rodapé e numeração de páginas.
6. WHEN o mesmo Shared_Layout aparecer em duas ou mais páginas do mesmo relatório, THE QuestPdf_Adapter SHALL preservar a estrutura configurada em cada ocorrência.
7. WHEN o mesmo Report_Component aparecer mais de uma vez com o mesmo Theme, THE QuestPdf_Adapter SHALL aplicar os mesmos valores de tipografia, cor e espaçamento a cada ocorrência.
8. THE Theme SHALL permitir configurar tipografia sem alterar a Report_Definition.
9. THE Theme SHALL permitir configurar cores sem alterar a Report_Definition.
10. THE Theme SHALL permitir configurar espaçamento sem alterar a Report_Definition.
11. WHEN a aplicação configurar o QuestPdf_Adapter, THE QuestPdf_Adapter SHALL exigir uma QuestPDF_License_Configuration explícita.
12. IF a QuestPDF_License_Configuration estiver ausente, THEN THE Startup_Validation SHALL retornar um erro de configuração identificável.
13. IF a QuestPDF_License_Configuration contiver um valor não suportado pelo adaptador, THEN THE Startup_Validation SHALL retornar um erro de configuração identificável.
14. IF o QuestPDF produzir uma falha de renderização, THEN THE QuestPdf_Adapter SHALL convertê-la em um Pipeline_Stage_Error.
15. WHEN o QuestPdf_Adapter converter uma falha, THE Pipeline_Stage_Error SHALL omitir nomes de tipos e namespaces QuestPDF da interface retornada ao consumidor.
16. WHEN a versão interna do QuestPDF mudar sem alteração observável da Public_API ou do comportamento documentado, THE Package_Changelog do QuestPdf_Adapter SHALL classificar a mudança como compatível.

### Requirement 5: Saídas em bytes e stream

**User Story:** Como consumidor da biblioteca, quero gerar relatórios em bytes ou stream, para que eu possa atender downloads, armazenamento e processamento sem duplicar regras de relatório.

#### Acceptance Criteria

1. WHEN uma Report_Request solicitar Byte_Output, THE Generation_Pipeline SHALL retornar todos os bytes de um documento PDF completo no Report_Result.
2. WHEN uma Report_Request solicitar Stream_Output, THE Generation_Pipeline SHALL escrever um documento PDF completo no fluxo fornecido pelo consumidor.
3. WHEN a geração em Byte_Output terminar com sucesso, THE Report_Result SHALL conter bytes reconhecíveis por um leitor compatível com a versão PDF declarada.
4. WHEN a geração em Stream_Output terminar com sucesso, THE Stream_Output SHALL conter bytes reconhecíveis por um leitor compatível com a versão PDF declarada.
5. WHEN uma Report_Request solicitar Stream_Output, THE Generation_Pipeline SHALL iniciar a escrita na posição atual do fluxo.
6. WHEN uma Report_Request solicitar Stream_Output, THE Generation_Pipeline SHALL preservar todos os bytes anteriores à posição inicial do fluxo.
7. WHEN Byte_Output e Stream_Output forem gerados com a mesma Report_Request e configuração, THE Report_Library SHALL produzir Logical_Report_Content equivalente nas duas saídas.
8. IF o fluxo de Stream_Output não permitir escrita, THEN THE Generation_Pipeline SHALL retornar um Pipeline_Stage_Error antes de invocar o Renderer.
9. IF uma falha ocorrer durante a escrita de Stream_Output, THEN THE Generation_Pipeline SHALL retornar um Pipeline_Stage_Error sem retornar estado de sucesso.
10. WHEN a geração em Stream_Output terminar com sucesso, THE Generation_Pipeline SHALL manter o fluxo aberto.
11. IF a geração em Stream_Output falhar, THEN THE Generation_Pipeline SHALL manter o fluxo aberto.
12. THE Generation_Pipeline SHALL atribuir ao consumidor a responsabilidade de reposicionar, descarregar e encerrar o fluxo de Stream_Output.

### Requirement 6: Registro, validação e localização

**User Story:** Como desenvolvedor de aplicação, quero registrar relatórios, validar solicitações e localizar textos, para que a geração seja previsível em diferentes módulos e culturas.

#### Acceptance Criteria

1. THE Report_Registry SHALL aceitar Report_Identifiers com comprimento entre 1 e 128 caracteres inclusive.
2. IF um Report_Identifier possuir zero caracteres, THEN THE Report_Registry SHALL retornar um erro de validação identificável.
3. IF um Report_Identifier possuir mais de 128 caracteres, THEN THE Report_Registry SHALL retornar um erro de validação identificável.
4. THE Report_Registry SHALL associar cada Report_Identifier válido a exatamente uma Report_Definition.
5. WHEN uma Report_Definition for registrada com um Report_Identifier disponível, THE Report_Registry SHALL preservar a associação até uma operação explícita de remoção ou substituição.
6. IF uma Report_Definition for registrada com um Report_Identifier já existente, THEN THE Report_Registry SHALL retornar um erro de conflito identificável.
7. IF um registro entrar em conflito, THEN THE Report_Registry SHALL preservar sem alteração a Report_Definition anteriormente associada.
8. THE Generation_Pipeline SHALL validar todos os campos obrigatórios de cada Report_Request.
9. THE Generation_Pipeline SHALL validar todas as opções suportadas de cada Report_Request.
10. WHEN uma Report_Request informar uma Supported_Culture, THE Localization_Service SHALL selecionar a cultura informada.
11. IF uma Report_Request não informar cultura, THEN THE Localization_Service SHALL selecionar a Default_Culture configurada.
12. IF uma Report_Request informar uma cultura não cadastrada, THEN THE Localization_Service SHALL retornar um Pipeline_Stage_Error contendo o identificador da cultura.
13. IF uma chave não existir na cultura selecionada, THEN THE Localization_Service SHALL consultar a Fallback_Culture configurada.
14. IF uma chave não existir na Fallback_Culture, THEN THE Localization_Service SHALL retornar um Pipeline_Stage_Error contendo a chave ausente.
15. IF uma chave não existir na Fallback_Culture, THEN THE Pipeline_Stage_Error SHALL conter a cultura selecionada e a Fallback_Culture consultada.
16. WHEN a mesma Report_Request for validada repetidamente sem alteração de entrada ou configuração, THE Generation_Pipeline SHALL produzir o mesmo conjunto ordenado de erros.
17. WHEN a mesma chave for localizada repetidamente sem alteração de entrada ou configuração, THE Localization_Service SHALL produzir o mesmo texto ou o mesmo Pipeline_Stage_Error.

### Requirement 7: Gestão segura de ativos

**User Story:** Como responsável pela segurança, quero controlar a origem e o uso de ativos, para que relatórios não permitam leitura indevida de arquivos ou consumo descontrolado de recursos.

#### Acceptance Criteria

1. THE Asset_Policy SHALL exigir pelo menos uma origem local autorizada ou a habilitação explícita de Remote_Assets.
2. THE Asset_Policy SHALL exigir pelo menos um formato de Asset em uma lista de formatos permitidos.
3. THE Asset_Policy SHALL aceitar um tamanho máximo configurado entre 1 byte e 10 MiB inclusive.
4. THE Asset_Policy SHALL aceitar Asset_Identifiers com comprimento entre 1 e 256 caracteres inclusive.
5. THE Asset_Policy SHALL aceitar somente Asset_Identifiers relativos formados por letras, dígitos, ponto, hífen, sublinhado ou barra.
6. IF um Asset_Identifier for absoluto, THEN THE Asset_Provider SHALL rejeitar a solicitação antes de acessar qualquer recurso.
7. IF um Asset_Identifier contiver um segmento `..`, THEN THE Asset_Provider SHALL rejeitar a solicitação antes de acessar qualquer recurso.
8. IF um Asset_Identifier contiver um caractere fora do conjunto permitido, THEN THE Asset_Provider SHALL rejeitar a solicitação antes de acessar qualquer recurso.
9. WHEN uma Report_Definition solicitar um Asset autorizado, THE Asset_Provider SHALL fornecer o conteúdo sem revelar caminho físico ou endereço remoto.
10. IF um Asset resolver para uma origem fora das origens locais autorizadas, THEN THE Asset_Provider SHALL rejeitar a solicitação antes de ler o conteúdo.
11. IF um Asset exceder o tamanho máximo configurado, THEN THE Asset_Provider SHALL interromper a leitura ao detectar o primeiro byte excedente.
12. IF o formato detectado de um Asset estiver fora dos formatos permitidos, THEN THE Asset_Provider SHALL rejeitar o Asset antes da renderização.
13. WHEN uma falha de Asset for registrada, THE Report_Library SHALL omitir o conteúdo binário do Asset.
14. WHEN uma falha de Asset for registrada, THE Report_Library SHALL omitir caminhos físicos completos.
15. WHEN uma falha de Asset for registrada, THE Report_Library SHALL omitir credenciais, cabeçalhos de autorização e valores de parâmetros de consulta.
16. THE Asset_Policy SHALL manter Remote_Assets desabilitados até habilitação explícita.
17. WHERE Remote_Assets estiverem habilitados, THE Asset_Policy SHALL exigir uma lista não vazia de esquemas autorizados.
18. WHERE Remote_Assets estiverem habilitados, THE Asset_Policy SHALL exigir uma lista não vazia de hosts autorizados.
19. WHERE Remote_Assets estiverem habilitados, THE Asset_Policy SHALL aceitar um timeout configurado entre 1 e 120 segundos inclusive.
20. WHERE Remote_Assets estiverem habilitados, THE Asset_Policy SHALL limitar o download ao menor valor entre o limite remoto configurado e 10 MiB.
21. WHEN o Asset_Provider receber uma resposta de redirecionamento remoto, THE Asset_Provider SHALL validar o esquema e o host do destino antes de seguir o redirecionamento.
22. IF um redirecionamento remoto apontar para esquema ou host não autorizado, THEN THE Asset_Provider SHALL rejeitar o redirecionamento antes de acessar o destino.
23. IF uma cadeia remota exceder cinco redirecionamentos, THEN THE Asset_Provider SHALL interromper a solicitação com um Pipeline_Stage_Error.
24. IF uma solicitação remota exceder o timeout configurado, THEN THE Asset_Provider SHALL interromper a solicitação com um Pipeline_Stage_Error.
25. IF um download remoto exceder o limite configurado, THEN THE Asset_Provider SHALL interromper a leitura ao detectar o primeiro byte excedente.

### Requirement 8: Integração ASP.NET Core

**User Story:** Como desenvolvedor ASP.NET Core, quero registrar e retornar relatórios usando padrões do framework, para que a integração exija pouca configuração específica.

#### Acceptance Criteria

1. THE AspNetCore_Package SHALL fornecer extensões de DependencyInjection para registrar Generation_Pipeline, Report_Registry, Localization_Service, Asset_Provider e Renderer.
2. WHEN a aplicação registrar a Report_Library uma vez, THE AspNetCore_Package SHALL disponibilizar exatamente uma implementação de Renderer para resolução unitária.
3. IF uma aplicação registrar zero implementações de Renderer, THEN THE Startup_Validation SHALL retornar um erro de configuração identificável.
4. IF uma aplicação registrar mais de uma implementação de Renderer para resolução unitária, THEN THE Startup_Validation SHALL retornar um erro de configuração identificável.
5. THE Startup_Validation SHALL validar QuestPDF_License_Configuration, culturas, Fallback_Culture, Asset_Policy e seleção de Renderer antes de aceitar solicitações.
6. IF uma opção obrigatória estiver ausente ou inválida, THEN THE Startup_Validation SHALL retornar um erro contendo o nome da opção.
7. WHEN a geração em Byte_Output terminar com sucesso, THE HTTP_Result SHALL responder com status 200.
8. WHEN a geração em Byte_Output terminar com sucesso, THE HTTP_Result SHALL responder com tipo de mídia `application/pdf`.
9. WHEN a geração em Byte_Output terminar com sucesso, THE HTTP_Result SHALL aplicar o nome de arquivo do Report_Result ao cabeçalho `Content-Disposition`.
10. WHEN a geração em Stream_Output terminar com sucesso, THE HTTP_Result SHALL responder com status 200 e tipo de mídia `application/pdf`.
11. IF a validação da Report_Request falhar antes do início da resposta, THEN THE HTTP_Result SHALL responder com status 400.
12. IF o Report_Identifier não estiver registrado antes do início da resposta, THEN THE HTTP_Result SHALL responder com status 404.
13. IF um Asset solicitado for rejeitado antes do início da resposta, THEN THE HTTP_Result SHALL responder com status 422.
14. IF a renderização falhar antes do início da resposta, THEN THE HTTP_Result SHALL responder com status 500 e um código de erro estável.
15. IF uma falha ocorrer depois do início de uma resposta em stream, THEN THE HTTP_Result SHALL encerrar a resposta sem informar conclusão bem-sucedida.
16. WHEN um cliente cancelar a requisição HTTP, THE AspNetCore_Package SHALL propagar o mesmo sinal de cancelamento para a Generation_Pipeline.
17. IF o cancelamento ocorrer antes do início da resposta HTTP, THEN THE HTTP_Result SHALL encerrar o processamento sem produzir um Report_Result de sucesso.

### Requirement 9: Documentação técnica e exemplos

**User Story:** Como consumidor ou mantenedor, quero documentação completa e exemplos executáveis, para que instalação, uso, extensão e manutenção sejam verificáveis.

#### Acceptance Criteria

1. THE Public_API de cada Class Library SHALL possuir XML_Documentation em todos os tipos públicos.
2. THE Public_API de cada Class Library SHALL possuir XML_Documentation em todos os membros públicos.
3. THE XML_Documentation SHALL descrever cada parâmetro público.
4. THE XML_Documentation SHALL descrever cada valor de retorno público.
5. THE XML_Documentation SHALL descrever cada exceção pública documentada.
6. THE XML_Documentation SHALL descrever o comportamento de cancelamento de cada operação cancelável.
7. WHEN uma Class Library for compilada em configuração Release, THE Solution SHALL gerar o arquivo XML_Documentation correspondente.
8. IF a compilação Release detectar XML_Documentation ausente na Public_API, THEN THE Solution SHALL falhar a compilação.
9. THE Abstractions_Package SHALL possuir um Package_README com finalidade, instalação, conceitos e exemplo de implementação de contratos.
10. THE Core_Package SHALL possuir um Package_README com Generation_Pipeline, registro, validação, localização e Assets.
11. THE QuestPdf_Adapter SHALL possuir um Package_README com instalação, licença, Shared_Layout, Report_Components, Themes e renderização.
12. THE AspNetCore_Package SHALL possuir um Package_README com DependencyInjection, endpoints, HTTP_Results e mapeamento de erros.
13. WHEN uma release for produzida, THE API_Reference SHALL ser gerada a partir da XML_Documentation dos assemblies da mesma release.
14. WHEN uma release for produzida, THE API_Reference SHALL identificar a mesma versão dos NuGet_Packages publicados.
15. THE Samples_Project SHALL incluir um exemplo executável de Byte_Output.
16. THE Samples_Project SHALL incluir um exemplo executável de Stream_Output.
17. THE Samples_Project SHALL incluir um exemplo executável de Shared_Layout e Theme.
18. THE Samples_Project SHALL incluir um exemplo executável de localização com Fallback_Culture.
19. THE Samples_Project SHALL incluir um exemplo executável de Asset autorizado.
20. THE Samples_Project SHALL incluir um End_To_End_Example de integração ASP.NET Core.
21. WHEN uma alteração modificar comportamento documentado, THE Report_Library SHALL atualizar na mesma mudança a documentação ou o exemplo afetado.
22. WHEN os exemplos forem validados pela integração contínua, THE Samples_Project SHALL compilar em configuração Release sem avisos tratados como erro.
23. WHEN os exemplos forem validados pela integração contínua, THE Samples_Project SHALL executar com sucesso todos os cenários automatizáveis.

### Requirement 10: Versionamento, commits e compatibilidade

**User Story:** Como mantenedor e consumidor, quero histórico e versões previsíveis, para que seja possível identificar impacto, compatibilidade e origem de cada alteração.

#### Acceptance Criteria

1. THE Abstractions_Package SHALL possuir uma versão Semantic_Versioning independente.
2. THE Core_Package SHALL possuir uma versão Semantic_Versioning independente.
3. THE QuestPdf_Adapter SHALL possuir uma versão Semantic_Versioning independente.
4. THE AspNetCore_Package SHALL possuir uma versão Semantic_Versioning independente.
5. WHEN uma alteração incompatível afetar um pacote, THE Release_Pipeline SHALL exigir incremento MAJOR somente do pacote afetado.
6. WHEN uma funcionalidade compatível for adicionada a um pacote, THE Release_Pipeline SHALL exigir incremento MINOR do pacote afetado.
7. WHEN uma correção compatível afetar um pacote, THE Release_Pipeline SHALL exigir incremento PATCH do pacote afetado.
8. THE Compatibility_Matrix SHALL informar a versão mínima suportada do .NET para cada versão dos quatro pacotes.
9. THE Compatibility_Matrix SHALL informar as versões suportadas do ASP.NET Core para cada versão do AspNetCore_Package.
10. WHEN uma versão de .NET ou ASP.NET Core perder suporte, THE Package_Changelog do pacote afetado SHALL registrar a remoção planejada antes da release incompatível.
11. THE Conventional_Commit SHALL utilizar um tipo entre `feat`, `fix`, `docs`, `style`, `refactor`, `perf`, `test`, `build`, `ci`, `chore` e `revert`.
12. THE Conventional_Commit SHALL incluir um escopo não vazio correspondente ao pacote ou à área afetada.
13. THE Conventional_Commit SHALL incluir uma descrição não vazia após `type(scope):`.
14. WHEN um commit introduzir alteração incompatível, THE Conventional_Commit SHALL incluir `!` no cabeçalho ou um rodapé `BREAKING CHANGE:`.
15. IF um commit não atender à estrutura de Conventional_Commit, THEN THE Release_Pipeline SHALL rejeitar a publicação.
16. WHEN uma release for criada, THE Release_Pipeline SHALL calcular o impacto de versão por pacote a partir das alterações desde a release anterior.
17. IF a versão proposta de um pacote for menor que o incremento exigido pelo impacto calculado, THEN THE Release_Pipeline SHALL bloquear a publicação do pacote.
18. IF a versão proposta de um pacote for maior que o incremento justificado sem decisão documentada, THEN THE Release_Pipeline SHALL bloquear a publicação do pacote.
19. THE Compatibility_Matrix SHALL registrar .NET 10 como a versão mínima inicialmente suportada e `net10.0` como o Target_Framework inicial dos quatro pacotes publicáveis.
20. THE Compatibility_Matrix SHALL registrar a compatibilidade com .NET Framework 4.8.1 via projeto `IATec.Report.Framework` (isolado, não um dos quatro pacotes publicáveis). O alvo `net481` empirically provado com QuestPDF 2025.1.1/2026.9.2; requer polyfills (IsExternalInit, RequiredMember), Helper `Guard`, `ImmutableSet<T>` portátil e LangVersion=latest. Caveat: execução de testes .NET Framework requer Windows com .NET Framework 4.8.1; build em macOS/Linux ok para código #if-condicional. Se a estate incluir Windows Server 2016/2019, o teto é `net48` (sem 4.8.1).
21. THE Compatibility_Matrix SHALL registrar ASP.NET Core 10 como a versão mínima inicialmente suportada pelo AspNetCore_Package.

### Requirement 11: Changelog específico por Class Library

**User Story:** Como consumidor de um pacote, quero um changelog específico, para que eu veja apenas mudanças que podem afetar o pacote utilizado.

#### Acceptance Criteria

1. THE Abstractions_Package SHALL manter exatamente um Package_Changelog exclusivo.
2. THE Core_Package SHALL manter exatamente um Package_Changelog exclusivo.
3. THE QuestPdf_Adapter SHALL manter exatamente um Package_Changelog exclusivo.
4. THE AspNetCore_Package SHALL manter exatamente um Package_Changelog exclusivo.
5. WHEN um commit alterar uma Class Library, THE Package_Changelog correspondente SHALL referenciar o identificador do commit.
6. WHEN um commit não alterar código, Public_API, documentação ou dependências de uma Class Library, THE Package_Changelog dessa Class Library SHALL omitir o commit.
7. WHEN uma alteração afetar mais de uma Class Library, THE Package_Changelog de cada Class Library afetada SHALL descrever somente o impacto sobre a própria Class Library.
8. WHEN uma versão de Class Library for publicada, THE Package_Changelog correspondente SHALL incluir a versão Semantic_Versioning.
9. WHEN uma versão de Class Library for publicada, THE Package_Changelog correspondente SHALL incluir a data no formato ISO 8601 `YYYY-MM-DD`.
10. WHEN uma versão de Class Library for publicada, THE Package_Changelog correspondente SHALL classificar cada entrada como Added, Changed, Deprecated, Removed, Fixed ou Security.
11. WHEN uma alteração incompatível for registrada, THE Package_Changelog correspondente SHALL incluir instruções de migração para o consumidor.
12. WHEN uma validação de release detectar alteração pertinente sem entrada no Package_Changelog, THE Release_Pipeline SHALL bloquear a publicação do pacote afetado.
13. WHEN uma validação de release detectar entrada sem alteração pertinente no pacote, THE Release_Pipeline SHALL bloquear a publicação do pacote afetado.
14. WHEN uma validação de release detectar uma referência de commit inexistente no histórico avaliado, THE Release_Pipeline SHALL bloquear a publicação do pacote afetado.
15. WHEN uma validação de release detectar impacto descrito no Package_Changelog de outra Class Library, THE Release_Pipeline SHALL bloquear a publicação até a correção do escopo da entrada.

### Requirement 12: Testes e qualidade

**User Story:** Como mantenedor, quero testes automatizados de contratos, comportamento e integração, para que releases preservem a compatibilidade e a qualidade da geração.

#### Acceptance Criteria

1. THE Tests_Project SHALL verificar o fluxo de sucesso completo da Generation_Pipeline.
2. THE Tests_Project SHALL verificar separadamente cada erro de etapa definido para a Generation_Pipeline.
3. THE Tests_Project SHALL verificar conflitos e preservação de estado do Report_Registry.
4. THE Tests_Project SHALL verificar culturas suportadas, Default_Culture e Fallback_Culture.
5. THE Tests_Project SHALL verificar cada regra da Asset_Policy.
6. WHEN os metadados da Public_API fora do QuestPdf_Adapter forem testados, THE Tests_Project SHALL detectar qualquer referência a assembly, namespace ou tipo QuestPDF.
7. WHEN Abstractions_Package e Core_Package forem testados sem o assembly QuestPDF, THE Tests_Project SHALL verificar carregamento e execução com Renderer alternativo.
8. WHEN Report_Definitions válidas variarem em dados, textos, Assets e paginação suportados, THE Tests_Project SHALL verificar equivalência de Logical_Report_Content entre Byte_Output e Stream_Output.
9. WHEN Report_Requests inválidas variarem nos campos obrigatórios e opções suportadas, THE Tests_Project SHALL verificar a ausência de invocação do Renderer.
10. WHEN Asset_Identifiers incluírem caminhos absolutos, segmentos `..` ou caracteres inválidos, THE Tests_Project SHALL verificar a rejeição antes de qualquer acesso ao recurso.
11. THE Tests_Project SHALL conter testes de integração representativos para registro e resolução por DependencyInjection.
12. THE Tests_Project SHALL conter testes de integração para cada mapeamento de status do HTTP_Result.
13. THE Tests_Project SHALL conter testes de regressão estrutural para Shared_Layout, paginação, localização e Theme.
14. WHEN a Public_API for comparada com a última versão estável, THE Release_Pipeline SHALL detectar remoções, renomeações e alterações incompatíveis de assinatura.
15. WHEN a análise de compatibilidade detectar uma alteração incompatível, THE Release_Pipeline SHALL verificar o incremento MAJOR do pacote afetado.
16. WHEN uma solicitação de geração for cancelada, THE Tests_Project SHALL verificar a ausência de Report_Result de sucesso.
17. WHEN uma solicitação de geração for cancelada, THE Generation_Pipeline SHALL encerrar o processamento em até 5 segundos após observar o sinal de cancelamento.
18. WHEN qualquer teste obrigatório falhar, THE Release_Pipeline SHALL bloquear o empacotamento para publicação.

### Requirement 13: Licenciamento e conformidade

**User Story:** Como responsável pela distribuição, quero licenças e avisos claros, para que consumidores conheçam as condições de uso da biblioteca e de suas dependências.

#### Acceptance Criteria

1. THE Report_Library SHALL incluir exatamente um arquivo de licença próprio na raiz da Solution.
2. THE Report_Library SHALL identificar a licença raiz por uma expressão SPDX válida.
3. THE Package_Manifest de cada NuGet_Package SHALL declarar a mesma expressão SPDX do arquivo de licença raiz.
4. THE QuestPdf_Adapter SHALL documentar que o QuestPDF possui termos de licença aplicáveis ao consumidor.
5. THE QuestPdf_Adapter SHALL incluir um link HTTPS para a documentação oficial de licenciamento do QuestPDF.
6. THE QuestPdf_Adapter SHALL documentar como selecionar cada QuestPDF_License_Configuration suportada pelo adaptador.
7. THE Report_Library SHALL manter um inventário de todas as dependências diretas distribuídas e das respectivas licenças.
8. THE Report_Library SHALL manter um inventário de todas as dependências transitivas distribuídas e das respectivas licenças.
9. WHEN uma dependência ou versão nova for proposta, THE Release_Pipeline SHALL validar a expressão SPDX contra a política de licenças permitidas.
10. IF uma dependência possuir licença ausente ou desconhecida, THEN THE Release_Pipeline SHALL bloquear a publicação até uma decisão documentada.
11. IF uma dependência possuir licença incompatível com a política, THEN THE Release_Pipeline SHALL bloquear a publicação até uma decisão documentada.
12. WHEN um NuGet_Package for criado, THE Release_Pipeline SHALL incluir todos os avisos de terceiros exigidos pelas dependências distribuídas.
13. IF o inventário indicar um aviso obrigatório ausente, THEN THE Release_Pipeline SHALL bloquear a publicação do pacote afetado.
14. IF um aviso de terceiros não corresponder a uma dependência distribuída, THEN THE Release_Pipeline SHALL bloquear a publicação até a correção do inventário ou do aviso.

### Requirement 14: Empacotamento e publicação NuGet

**User Story:** Como consumidor, quero pacotes NuGet reproduzíveis e completos, para que eu possa instalar versões verificadas com dependências e documentação corretas.

#### Acceptance Criteria

1. THE Abstractions_Package SHALL produzir um NuGet_Package e um Symbol_Package independentes.
2. THE Core_Package SHALL produzir um NuGet_Package e um Symbol_Package independentes.
3. THE QuestPdf_Adapter SHALL produzir um NuGet_Package e um Symbol_Package independentes.
4. THE AspNetCore_Package SHALL produzir um NuGet_Package e um Symbol_Package independentes.
5. THE Core_Package SHALL declarar uma faixa da Abstractions_Package com limite inferior inclusivo na versão validada e limite superior exclusivo na próxima versão MAJOR.
6. THE QuestPdf_Adapter SHALL declarar faixas das dependências da Report_Library com limite inferior inclusivo nas versões validadas e limite superior exclusivo nas próximas versões MAJOR.
7. THE QuestPdf_Adapter SHALL declarar uma faixa do QuestPDF com limite inferior inclusivo na versão validada e limite superior exclusivo na próxima versão MAJOR.
8. THE AspNetCore_Package SHALL declarar faixas das dependências da Report_Library com limite inferior inclusivo nas versões validadas e limite superior exclusivo nas próximas versões MAJOR.
9. THE AspNetCore_Package SHALL declarar uma faixa do ASP.NET Core com limite inferior inclusivo na versão validada e limite superior exclusivo na próxima versão MAJOR.
10. THE Package_Manifest de cada NuGet_Package SHALL incluir identificador, versão, descrição, autores, expressão SPDX, URL HTTPS do repositório e indicador de publicação de símbolos.
11. WHEN um NuGet_Package for criado, THE Release_Pipeline SHALL incluir Package_README, XML_Documentation e Package_Changelog pertinentes.
12. WHEN um Symbol_Package for criado, THE Release_Pipeline SHALL incluir símbolos portáveis e informações de origem correspondentes ao NuGet_Package da mesma versão.
13. WHEN uma release for candidata à publicação, THE Release_Pipeline SHALL restaurar dependências usando arquivos de bloqueio versionados.
14. WHEN uma release for candidata à publicação, THE Release_Pipeline SHALL compilar todos os projetos em configuração Release.
15. WHEN uma release for candidata à publicação, THE Release_Pipeline SHALL executar todos os testes obrigatórios.
16. WHEN uma release for candidata à publicação, THE Release_Pipeline SHALL validar compatibilidade de Public_API, versões, changelogs, licenças e manifests.
17. WHEN uma release for candidata à publicação, THE Release_Pipeline SHALL criar e inspecionar cada NuGet_Package e Symbol_Package afetado.
18. WHEN o mesmo commit, versão, SDK, sistema operacional, arquivos de bloqueio e propriedades de build forem utilizados, THE Release_Pipeline SHALL produzir NuGet_Packages idênticos byte a byte.
19. WHEN o mesmo commit, versão, SDK, sistema operacional, arquivos de bloqueio e propriedades de build forem utilizados, THE Release_Pipeline SHALL produzir Symbol_Packages idênticos byte a byte.
20. IF um identificador e uma versão já existirem no repositório de pacotes, THEN THE Release_Pipeline SHALL rejeitar a republicação antes do envio do artefato.
21. WHEN todas as validações de release terminarem com sucesso, THE Release_Pipeline SHALL publicar somente os pacotes com alterações pertinentes desde a versão anterior.
22. IF qualquer validação de release falhar, THEN THE Release_Pipeline SHALL preservar Diagnostic_Artifacts sem publicar pacotes.
23. IF uma release falhar, THEN THE Release_Pipeline SHALL reter os Diagnostic_Artifacts por no mínimo 30 dias.
24. WHEN Diagnostic_Artifacts forem armazenados, THE Release_Pipeline SHALL remover credenciais, tokens e segredos antes da retenção.

### Requirement 15: Boas práticas de engenharia e tecnologias estáveis

**User Story:** Como mantenedor e consumidor, quero tecnologias estáveis e práticas de engenharia verificáveis, para que a biblioteca permaneça segura, sustentável e previsível durante desenvolvimento, atualização e operação.

#### Acceptance Criteria

1. THE Solution SHALL declarar o SDK .NET de versão MAJOR 10 como uma Stable_Version e uma Exact_Version.
2. WHEN o Bootstrap ou um Planned_Update selecionar dependências NuGet ou Dotnet_Tools, THE Solution SHALL selecionar a maior Stable_Version conforme Semantic_Versioning disponível nas fontes configuradas na data da seleção e compatível segundo o critério 3 deste requisito.
3. WHEN uma versão candidata de SDK, dependência NuGet ou Dotnet_Tool for avaliada, THE Release_Pipeline SHALL classificá-la como compatível somente após restauração, compilação de todos os projetos em configuração Release, execução de todos os testes obrigatórios, execução do Analyzer_Set, verificação do Code_Formatting e validação de compatibilidade concluírem com sucesso.
4. WHEN o Bootstrap ou um Planned_Update concluir a seleção do SDK, de uma dependência NuGet ou de um Dotnet_Tool, THE Solution SHALL registrar a versão selecionada como Exact_Version.
5. WHEN o Bootstrap ou um Planned_Update concluir a seleção de dependências NuGet, THE Solution SHALL atualizar e versionar os Lockfiles com as versões diretas e transitivas exatas na mesma mudança.
6. WHEN a Release_Pipeline restaurar dependências, THE Release_Pipeline SHALL utilizar os Lockfiles em modo bloqueado e falhar quando a restauração exigir alteração dos Lockfiles.
7. WHEN o Bootstrap ou um Planned_Update concluir a seleção de um Dotnet_Tool, THE Solution SHALL registrar a Exact_Version do Dotnet_Tool em um manifesto versionado na mesma mudança.
8. WHEN uma validação detectar um Floating_Range na declaração do SDK, de uma dependência NuGet ou de um Dotnet_Tool, THE Release_Pipeline SHALL falhar antes da restauração de dependências, da compilação ou da execução da ferramenta correspondente.
9. WHEN uma validação detectar uma Pre_Release_Version do SDK .NET, THE Release_Pipeline SHALL falhar antes da compilação da Solution.
10. WHEN uma validação detectar uma Pre_Release_Version em uma dependência NuGet direta ou transitiva, THE Release_Pipeline SHALL falhar antes da restauração de dependências.
11. WHEN uma validação detectar uma Pre_Release_Version em um Dotnet_Tool, THE Release_Pipeline SHALL falhar antes da execução do Dotnet_Tool.
12. WHEN o identificador de uma versão contiver, sem distinção entre letras maiúsculas e minúsculas, preview, alpha, beta, `rc`, nightly, canary, `dev` ou designação equivalente, ou a fonte configurada classificar a versão como não estável, THE Release_Pipeline SHALL classificar a versão como Pre_Release_Version.
13. WHEN um Planned_Update for proposto, THE Report_Library SHALL registrar no Update_Pull_Request o componente atualizado, a versão atual, a versão proposta, a data da seleção e as evidências das validações do critério 3 deste requisito antes da integração na branch de destino.
14. WHEN um Update_Pull_Request for validado, THE Release_Pipeline SHALL restaurar os Lockfiles em modo bloqueado, compilar todos os projetos em configuração Release, executar todos os testes obrigatórios, executar o Analyzer_Set, verificar o Code_Formatting e validar a compatibilidade.
15. WHEN um Update_Pull_Request for integrado, THE Release_Pipeline SHALL exigir uma etapa separada de implantação em produção com aprovação manual explícita.
16. WHEN o Analyzer_Set inspecionar código da Solution, THE Release_Pipeline SHALL rejeitar o uso de qualquer Obsolete_API.
17. THE Solution SHALL habilitar Nullable_Reference_Types nos seis projetos definidos no critério 1 do Requirement 1.
18. THE Solution SHALL executar o mesmo Analyzer_Set versionado nos seis projetos definidos no critério 1 do Requirement 1 durante a compilação.
19. WHEN a validação de Code_Formatting detectar divergência das regras versionadas, THE Release_Pipeline SHALL falhar antes do empacotamento.
20. THE Solution SHALL aplicar Warnings_As_Errors aos avisos do compilador e do Analyzer_Set nos seis projetos definidos no critério 1 do Requirement 1, sem exclusões globais, durante compilações de integração contínua e Release.
21. WHEN uma operação da Public_API executar trabalho de entrada, saída ou espera, THE Public_API SHALL expor a operação por uma API assíncrona.
22. WHEN uma operação assíncrona da Public_API executar trabalho de entrada, saída ou espera, THE Public_API SHALL aceitar um `CancellationToken`.
23. WHEN uma Cancellable_Operation invocar outra Cancellable_Operation, THE Report_Library SHALL propagar o `CancellationToken` recebido.
24. WHEN testes de arquitetura inspecionarem a Solution, THE Tests_Project SHALL rejeitar dependências de projeto fora das direções autorizadas no Requirement 1 e qualquer ciclo no grafo de projetos.
25. WHEN o Analyzer_Set inspecionar uma implementação, THE Release_Pipeline SHALL aplicar as regras automatizadas, configuradas e versionadas pela Solution, associadas aos SOLID_Principles.
26. WHEN a configuração inicial da Report_Library for criada, THE Report_Library SHALL aplicar Secure_Defaults com acesso a Remote_Assets desabilitado, tamanho máximo de 10 MiB por Asset, tempo limite de 30 segundos por acesso remoto, máximo de 5 redirecionamentos por acesso remoto e encerramento em estado seguro para falhas de validação.
27. IF uma validação de segurança falhar, THEN THE Report_Library SHALL encerrar a operação protegida antes de acessar o recurso correspondente.
28. WHEN uma mudança alterar comportamento observável, a Public_API, configuração ou procedimento de atualização, THE Report_Library SHALL incluir na mesma mudança testes automatizados para o comportamento novo ou alterado e atualizar toda XML_Documentation, Package_README, API_Reference e exemplo afetados.
29. IF nenhuma Stable_Version compatível de SDK, dependência NuGet ou Dotnet_Tool estiver disponível nas fontes configuradas, THEN THE Solution SHALL preservar as Exact_Versions e os Lockfiles vigentes e rejeitar a seleção de qualquer Pre_Release_Version.
