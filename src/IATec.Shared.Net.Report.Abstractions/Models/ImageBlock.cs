namespace IATec.Shared.Net.Report.Abstractions.Models;

/// <summary>Bloco de imagem referenciando um asset.</summary>
/// <param name="Asset">Identificador do asset.</param>
/// <param name="Fit">Modo de ajuste da imagem.</param>
/// <param name="Size">Tamanho desejado.</param>
public sealed record ImageBlock(AssetIdentifier Asset, ImageFit Fit, OptionalSize Size) : ReportBlock;
