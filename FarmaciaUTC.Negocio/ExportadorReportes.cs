using System.IO.Compression;
using System.Security;
using System.Text;

namespace FarmaciaUTC.Negocio.Reportes;

/// <summary>
/// Exporta cualquier tabla de reporte (ventas, productos, clientes o consultas)
/// a archivos nativos Excel (<c>.xlsx</c>) y PDF (<c>.pdf</c>) sin paquetes externos.
/// </summary>
public static class ExportadorReportes
{
    /// <summary>Genera un libro de Excel (<c>.xlsx</c> OpenXML) con los encabezados y filas indicados.</summary>
    public static void ExportarExcel(string rutaArchivo, string titulo, IReadOnlyList<string> encabezados, IReadOnlyList<string[]> filas)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rutaArchivo);
        if (File.Exists(rutaArchivo)) File.Delete(rutaArchivo);

        using var zip = ZipFile.Open(rutaArchivo, ZipArchiveMode.Create);

        EscribirEntrada(zip, "[Content_Types].xml", """
            <?xml version="1.0" encoding="UTF-8"?>
            <Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types">
              <Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/>
              <Default Extension="xml" ContentType="application/xml"/>
              <Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/>
              <Override PartName="/xl/worksheets/sheet1.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/>
            </Types>
            """);

        EscribirEntrada(zip, "_rels/.rels", """
            <?xml version="1.0" encoding="UTF-8"?>
            <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
              <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="xl/workbook.xml"/>
            </Relationships>
            """);

        EscribirEntrada(zip, "xl/workbook.xml", """
            <?xml version="1.0" encoding="UTF-8"?>
            <workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships">
              <sheets><sheet name="Reporte" sheetId="1" r:id="rId1"/></sheets>
            </workbook>
            """);

        EscribirEntrada(zip, "xl/_rels/workbook.xml.rels", """
            <?xml version="1.0" encoding="UTF-8"?>
            <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
              <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet1.xml"/>
            </Relationships>
            """);

        var sb = new StringBuilder();
        sb.Append("""<?xml version="1.0" encoding="UTF-8"?><worksheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main"><sheetData>""");
        AgregarFilaXml(sb, 1, [$"Farmacia UTC - {titulo} ({DateTime.Now:dd/MM/yyyy HH:mm})"]);
        AgregarFilaXml(sb, 2, encabezados);
        for (var i = 0; i < filas.Count; i++)
            AgregarFilaXml(sb, i + 3, filas[i]);
        sb.Append("</sheetData></worksheet>");

        EscribirEntrada(zip, "xl/worksheets/sheet1.xml", sb.ToString());
    }

    /// <summary>Genera un documento PDF 1.4 multipágina con formato tabular limpio.</summary>
    public static void ExportarPdf(string rutaArchivo, string titulo, IReadOnlyList<string> encabezados, IReadOnlyList<string[]> filas)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rutaArchivo);

        var anchoCol = Math.Max(8, 92 / Math.Max(1, encabezados.Count));
        var lineas = new List<string>
        {
            FormatearLinea(encabezados, anchoCol),
            new('-', Math.Min(96, anchoCol * encabezados.Count + (encabezados.Count - 1) * 2))
        };
        lineas.AddRange(filas.Select(f => FormatearLinea(f, anchoCol)));

        const int porPagina = 42;
        var paginas = lineas.Chunk(porPagina).DefaultIfEmpty(Array.Empty<string>()).ToList();

        using var ms = new MemoryStream();
        var offsets = new List<long>();
        void Escribir(string s) => ms.Write(Encoding.Latin1.GetBytes(s));
        int NuevoObj(string cuerpo) { offsets.Add(ms.Position); var id = offsets.Count; Escribir($"{id} 0 obj\n{cuerpo}\nendobj\n"); return id; }

        Escribir("%PDF-1.4\n");
        var idFuente = NuevoObj("<< /Type /Font /Subtype /Type1 /BaseFont /Courier /Encoding /WinAnsiEncoding >>");
        var idFuenteNegrita = NuevoObj("<< /Type /Font /Subtype /Type1 /BaseFont /Courier-Bold /Encoding /WinAnsiEncoding >>");

        var idsPaginas = new List<int>();
        var idCatalogoPaginas = offsets.Count + 1 + paginas.Count * 2;

        for (var p = 0; p < paginas.Count; p++)
        {
            var contenido = new StringBuilder();
            contenido.AppendLine("BT");
            contenido.AppendLine($"/F2 12 Tf 36 756 Td ({EscaparPdf($"FARMACIA UTC - {titulo}")}) Tj");
            contenido.AppendLine($"/F1 8 Tf 0 -14 Td ({EscaparPdf($"Generado: {DateTime.Now:dd/MM/yyyy HH:mm}   |   Página {p + 1} de {paginas.Count}")}) Tj");
            contenido.AppendLine("0 -18 Td");

            foreach (var linea in paginas[p])
                contenido.AppendLine($"({EscaparPdf(linea)}) Tj 0 -13 Td");
            contenido.AppendLine("ET");

            var bytesStream = Encoding.Latin1.GetBytes(contenido.ToString());
            var idContenido = NuevoObj($"<< /Length {bytesStream.Length} >>\nstream\n{contenido}endstream");
            idsPaginas.Add(NuevoObj($"<< /Type /Page /Parent {idCatalogoPaginas} 0 R /MediaBox [0 0 612 792] /Resources << /Font << /F1 {idFuente} 0 R /F2 {idFuenteNegrita} 0 R >> >> /Contents {idContenido} 0 R >>"));
        }

        var kids = string.Join(' ', idsPaginas.Select(id => $"{id} 0 R"));
        var idPagesReal = NuevoObj($"<< /Type /Pages /Kids [{kids}] /Count {idsPaginas.Count} >>");
        var idRoot = NuevoObj($"<< /Type /Catalog /Pages {idPagesReal} 0 R >>");

        var posXref = ms.Position;
        Escribir($"xref\n0 {offsets.Count + 1}\n0000000000 65535 f \n");
        foreach (var off in offsets)
            Escribir($"{off:D10} 00000 n \n");
        Escribir($"trailer\n<< /Size {offsets.Count + 1} /Root {idRoot} 0 R >>\nstartxref\n{posXref}\n%%EOF");

        File.WriteAllBytes(rutaArchivo, ms.ToArray());
    }

    private static void EscribirEntrada(ZipArchive zip, string nombre, string contenido)
    {
        using var writer = new StreamWriter(zip.CreateEntry(nombre).Open(), new UTF8Encoding(false));
        writer.Write(contenido.Trim());
    }

    private static void AgregarFilaXml(StringBuilder sb, int numFila, IReadOnlyList<string> valores)
    {
        sb.Append($"<row r=\"{numFila}\">");
        for (var c = 0; c < valores.Count; c++)
        {
            var col = (char)('A' + Math.Min(c, 25));
            sb.Append($"<c r=\"{col}{numFila}\" t=\"inlineStr\"><is><t>{SecurityElement.Escape(valores[c] ?? "")}</t></is></c>");
        }
        sb.Append("</row>");
    }

    private static string FormatearLinea(IReadOnlyList<string> celdas, int ancho) =>
        string.Join("  ", celdas.Select(c =>
        {
            var limpio = (c ?? "").Replace("₡", "CRC ").Replace("\r", "").Replace("\n", " ");
            return limpio.Length > ancho ? limpio[..(ancho - 1)] + "." : limpio.PadRight(ancho);
        }));

    private static string EscaparPdf(string texto) =>
        texto.Replace("₡", "CRC ").Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)");
}
