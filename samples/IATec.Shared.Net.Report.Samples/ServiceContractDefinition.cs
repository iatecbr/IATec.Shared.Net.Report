namespace IATec.Shared.Net.Report.Samples;
using System.Globalization;
using IATec.Shared.Net.Report.Abstractions.Interfaces;
using IATec.Shared.Net.Report.Abstractions.Models;
/// <summary>
/// A service contract with numbered clauses, a payment schedule and a signature page (parties and witnesses).
/// The text is Portuguese and uses only literal texts, so it needs no localization catalog. Signature areas are
/// table cells whose text keeps blank lines above a signature line; the table has no header and no borders.
/// </summary>
public sealed class ServiceContractDefinition : IReportDefinition<ServiceContractData>
{
    private static readonly CultureInfo Brazil = CultureInfo.GetCultureInfo("pt-BR");
    private const string SignatureLine = "______________________________________";
    /// <inheritdoc />
    public Type DataType => typeof(ServiceContractData);
    /// <inheritdoc />
    public ReportDocument Create(object data) => Create((ServiceContractData)data);
    /// <inheritdoc />
    public ReportDocument Create(ServiceContractData data)
    {
        ArgumentNullException.ThrowIfNull(data);
        var total = data.MonthlyFee * data.Months;
        var body = new List<ReportBlock>
        {
            new StackBlock(
            [
                new TextBlock(Text("CONTRATO DE PRESTAÇÃO DE SERVIÇOS"), TextRole.Title),
                new TextBlock(Text($"Contrato nº {data.Number}"), TextRole.Subtitle),
            ],
            SpacingToken.Small),
            new TextBlock(Text("QUADRO RESUMO DAS PARTES"), TextRole.Heading),
            PartiesTable(data),
            new TextBlock(Text("Pelo presente instrumento particular, as partes acima qualificadas resolvem firmar o presente contrato, que se regerá pelas cláusulas e condições seguintes."), TextRole.Body),
            Clause("CLÁUSULA 1ª - DO OBJETO", $"1.1. O presente contrato tem por objeto o {data.Subject}, a ser prestado pela CONTRATADA à CONTRATANTE, conforme o escopo acordado entre as partes."),
            Clause("CLÁUSULA 2ª - DO PRAZO", $"2.1. O contrato vigorará por {data.Months} ({Spell(data.Months)}) meses, contados da data de assinatura ({Date(data.SignDate)}), podendo ser renovado mediante termo aditivo assinado por ambas as partes."),
            Clause("CLÁUSULA 3ª - DO PREÇO E DA FORMA DE PAGAMENTO", $"3.1. Pela prestação dos serviços, a CONTRATANTE pagará à CONTRATADA o valor mensal de {Money(data.MonthlyFee)}, totalizando {Money(total)} no período, conforme o cronograma abaixo."),
            PaymentSchedule(data, total),
            Clause("CLÁUSULA 4ª - DAS OBRIGAÇÕES DA CONTRATADA", "4.1. Executar os serviços com diligência e qualidade técnica, observando os prazos acordados.\n4.2. Manter sigilo sobre todas as informações a que tiver acesso em razão deste contrato.\n4.3. Comunicar imediatamente qualquer fato que possa comprometer a execução dos serviços."),
            Clause("CLÁUSULA 5ª - DAS OBRIGAÇÕES DA CONTRATANTE", "5.1. Efetuar os pagamentos nas datas acordadas.\n5.2. Fornecer as informações e os acessos necessários à execução dos serviços.\n5.3. Designar um responsável para validar as entregas."),
            Clause("CLÁUSULA 6ª - DA CONFIDENCIALIDADE E DA PROTEÇÃO DE DADOS", "6.1. As partes comprometem-se a tratar os dados pessoais envolvidos na execução deste contrato em conformidade com a Lei nº 13.709/2018 (LGPD), utilizando-os exclusivamente para as finalidades aqui previstas."),
            Clause("CLÁUSULA 7ª - DA RESCISÃO", "7.1. Qualquer das partes poderá rescindir este contrato, sem ônus, mediante aviso prévio por escrito de 30 (trinta) dias.\n7.2. O descumprimento de qualquer cláusula sujeita a parte infratora a multa de 10% (dez por cento) sobre o valor total do contrato, sem prejuízo de perdas e danos."),
            Clause("CLÁUSULA 8ª - DO FORO", $"8.1. Fica eleito o {data.Jurisdiction} para dirimir quaisquer controvérsias oriundas deste contrato, com renúncia a qualquer outro, por mais privilegiado que seja."),
            new TextBlock(Text($"E, por estarem justas e contratadas, as partes assinam o presente instrumento em 2 (duas) vias de igual teor, na presença das testemunhas abaixo."), TextRole.Body),
            new PageBreakBlock(),
            new TextBlock(Text("FOLHA DE ASSINATURAS"), TextRole.Title),
            new TextBlock(Text($"Contrato nº {data.Number} - {data.Client.Name} e {data.Provider.Name}"), TextRole.Caption),
            new TextBlock(Text($"{data.City}, {Date(data.SignDate)}."), TextRole.Body),
            SignatureTable(
                "PARTES",
                [
                    ("CONTRATANTE", data.Client),
                    ("CONTRATADA", data.Provider),
                ]),
            WitnessTable(data),
            new TextBlock(Text("Rubrica das partes em todas as páginas deste instrumento. Este documento possui valor jurídico somente com as assinaturas de ambas as partes."), TextRole.Footer),
        };
        return new ReportDocument(new DocumentMetadata(
            $"Contrato {data.Number}",
            Author: data.Client.Name,
            Subject: "Contrato de prestação de serviços",
            Keywords: "contrato;assinatura"), body);
    }
    private static TableBlock PartiesTable(ServiceContractData data) => new(
        [
            new TableColumn(Text("Parte"), TableColumnAlignment.Left, TableColumnWidth.Constant(115)),
            new TableColumn(Text("Razão social"), TableColumnAlignment.Left, TableColumnWidth.Relative(3)),
            new TableColumn(Text("CNPJ"), TableColumnAlignment.Left, TableColumnWidth.Constant(110)),
            new TableColumn(Text("Endereço"), TableColumnAlignment.Left, TableColumnWidth.Relative(4)),
        ],
        [
            new TableRow([new TableCell(Text("CONTRATANTE"), Emphasize: true), TableCell.FromString(data.Client.Name), TableCell.FromString(data.Client.TaxId), TableCell.FromString(data.Client.Address)]),
            new TableRow([new TableCell(Text("CONTRATADA"), Emphasize: true), TableCell.FromString(data.Provider.Name), TableCell.FromString(data.Provider.TaxId), TableCell.FromString(data.Provider.Address)]),
        ],
        new TableOptions());
    private static StackBlock Clause(string title, string text) => new(
    [
        new TextBlock(Text(title), TextRole.Heading),
        new TextBlock(Text(text), TextRole.Body),
    ],
    SpacingToken.ExtraSmall);
    private static TableBlock PaymentSchedule(ServiceContractData data, decimal total)
    {
        var rows = new List<TableRow>();
        for (var i = 0; i < data.Months; i++)
        {
            rows.Add(new TableRow(
            [
                new TableCell(Text($"{i + 1:00}/{data.Months:00}"), TableColumnAlignment.Center),
                new TableCell(Text(Date(data.FirstDueDate.AddMonths(i))), TableColumnAlignment.Center),
                new TableCell(Text(Money(data.MonthlyFee)), TableColumnAlignment.Right),
            ]));
        }
        rows.Add(new TableRow(
        [
            new TableCell(Text("TOTAL DO CONTRATO"), ColumnSpan: 2),
            new TableCell(Text(Money(total)), TableColumnAlignment.Right),
        ],
        Emphasize: true));
        return new TableBlock(
            [
                new TableColumn(Text("Parcela"), TableColumnAlignment.Center, TableColumnWidth.Constant(70)),
                new TableColumn(Text("Vencimento"), TableColumnAlignment.Center, TableColumnWidth.Relative(1)),
                new TableColumn(Text("Valor"), TableColumnAlignment.Right, TableColumnWidth.Relative(1)),
            ],
            rows,
            new TableOptions(StripeMode: TableStripeMode.PerRow));
    }
    private static TableBlock SignatureTable(string heading, IReadOnlyList<(string Role, ContractParty Party)> parties) => new(
        parties.Select(p => new TableColumn(Text(p.Role), TableColumnAlignment.Center)).ToList(),
        [
            new TableRow(parties.Select(p => new TableCell(
                Text($"\n\n\n\n{SignatureLine}\n{p.Party.Representative}\n{p.Party.RepresentativeRole}\n{p.Party.Name}\nCNPJ {p.Party.TaxId}"),
                TableColumnAlignment.Center)).ToList()),
        ],
        new TableOptions(Bordered: false),
        [new TableColumnGroup(Text(heading), parties.Count, TableColumnAlignment.Center)]);
    private static TableBlock WitnessTable(ServiceContractData data) => new(
        data.Witnesses.Select((_, i) => new TableColumn(Text($"TESTEMUNHA {i + 1}"), TableColumnAlignment.Center)).ToList(),
        [
            new TableRow(data.Witnesses.Select(w => new TableCell(
                Text($"\n\n\n\n{SignatureLine}\n{w.Name}\n{w.Document}"),
                TableColumnAlignment.Center)).ToList()),
        ],
        new TableOptions(Bordered: false));
    private static LocalizedText Text(string text) => LocalizedText.FromString(text);
    private static string Money(decimal value) => value.ToString("C2", Brazil);
    private static string Date(DateOnly date) => date.ToString("dd 'de' MMMM 'de' yyyy", Brazil);
    private static string Spell(int number) => number switch
    {
        6 => "seis",
        12 => "doze",
        18 => "dezoito",
        24 => "vinte e quatro",
        36 => "trinta e seis",
        _ => number.ToString(CultureInfo.InvariantCulture),
    };
}
