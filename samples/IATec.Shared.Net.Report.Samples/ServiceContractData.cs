namespace IATec.Shared.Net.Report.Samples;
/// <summary>A contracting party.</summary>
/// <param name="Name">Legal name.</param>
/// <param name="TaxId">Tax identification number.</param>
/// <param name="Address">Registered address.</param>
/// <param name="Representative">Legal representative who signs.</param>
/// <param name="RepresentativeRole">Role of the representative.</param>
public sealed record ContractParty(string Name, string TaxId, string Address, string Representative, string RepresentativeRole);
/// <summary>A signature witness.</summary>
/// <param name="Name">Full name.</param>
/// <param name="Document">Identity document number.</param>
public sealed record ContractWitness(string Name, string Document);
/// <summary>Input of the service contract: every value printed in the contract comes from here.</summary>
/// <param name="Number">Contract number.</param>
/// <param name="Client">Party that hires the service.</param>
/// <param name="Provider">Party that provides the service.</param>
/// <param name="Subject">Object of the contract.</param>
/// <param name="MonthlyFee">Monthly fee in BRL.</param>
/// <param name="Months">Term in months.</param>
/// <param name="FirstDueDate">Due date of the first installment.</param>
/// <param name="City">City where the contract is signed.</param>
/// <param name="SignDate">Date of signature.</param>
/// <param name="Jurisdiction">Court that settles disputes.</param>
/// <param name="Witnesses">Signature witnesses.</param>
public sealed record ServiceContractData(
    string Number,
    ContractParty Client,
    ContractParty Provider,
    string Subject,
    decimal MonthlyFee,
    int Months,
    DateOnly FirstDueDate,
    string City,
    DateOnly SignDate,
    string Jurisdiction,
    IReadOnlyList<ContractWitness> Witnesses)
{
    /// <summary>Deterministic sample contract.</summary>
    /// <returns>A fully populated contract input.</returns>
    public static ServiceContractData Sample() => new(
        Number: "CT-2026/0412",
        Client: new ContractParty(
            "Northstar Holdings S.A.",
            "12.345.678/0001-90",
            "Av. Paulista, 1000, 12º andar, São Paulo/SP",
            "Marina Albuquerque Costa",
            "Diretora Financeira"),
        Provider: new ContractParty(
            "IATec Tecnologia Ltda.",
            "98.765.432/0001-10",
            "Rua das Acácias, 250, Belo Horizonte/MG",
            "Leonardo Albuquerque",
            "Sócio-Administrador"),
        Subject: "desenvolvimento, evolução e suporte da plataforma de geração de relatórios corporativos",
        MonthlyFee: 18_500m,
        Months: 12,
        FirstDueDate: new DateOnly(2026, 3, 10),
        City: "São Paulo",
        SignDate: new DateOnly(2026, 2, 16),
        Jurisdiction: "Foro Central da Comarca de São Paulo/SP",
        Witnesses:
        [
            new ContractWitness("Rafael Mendes Teixeira", "RG 12.345.678-9"),
            new ContractWitness("Camila Duarte Ferraz", "RG 98.765.432-1"),
        ]);
}
