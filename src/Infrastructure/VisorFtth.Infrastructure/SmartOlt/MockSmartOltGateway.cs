using VisorFtth.Application.Common;
using VisorFtth.Domain.OpticalNetwork;

namespace VisorFtth.Infrastructure.SmartOlt;

public sealed class MockSmartOltGateway : ISmartOltGateway
{
    public Task<IReadOnlyList<SmartOltOltDto>> GetOltsAsync(CancellationToken ct)
    {
        IReadOnlyList<SmartOltOltDto> olts =
        [
            new("1", "OLT-NORTE-HUAWEI-01", "Huawei-MA5800-X7", "10.20.1.10", false),
            new("2", "OLT-SUR-ZTE-02", "ZTE-C320", "10.20.1.11", false),
            new("3", "OLT-EXPANSION-03", "Huawei-MA5683T", "10.20.1.12", true)
        ];
        return Task.FromResult(olts);
    }

    public Task<IReadOnlyList<SmartOltOdbDto>> GetSplittersAsync(CancellationToken ct)
    {
        IReadOnlyList<SmartOltOdbDto> odbs =
        [
            new("101", "NAP-N01-A", -12.1192, -77.0315, "ODB-N01A", "1", "Sector Norte"),
            new("102", "NAP-N02-B", -12.1208, -77.0289, "ODB-N02B", "1", "Sector Norte"),
            new("103", "NAP-N03-C", -12.1181, -77.0268, "ODB-N03C", "1", "Sector Norte"),
            new("104", "NAP-C01-A", -12.1229, -77.0304, "ODB-C01A", "2", "Centro Comercial"),
            new("105", "NAP-C02-B", -12.1244, -77.0276, "ODB-C02B", "2", "Centro Comercial"),
            new("106", "NAP-C03-C", -12.1219, -77.0251, "ODB-C03C", "2", "Centro Comercial"),
            new("107", "NAP-S01-A", -12.1261, -77.0322, "ODB-S01A", "3", "Residencial Sur"),
            new("108", "NAP-S02-B", -12.1273, -77.0293, "ODB-S02B", "3", "Residencial Sur"),
            new("109", "NAP-S03-C", -12.1255, -77.0242, "ODB-S03C", "3", "Residencial Sur")
        ];
        return Task.FromResult(odbs);
    }

    public Task<IReadOnlyList<SmartOltCabinetDto>> GetCabinetsAsync(CancellationToken ct)
    {
        IReadOnlyList<SmartOltCabinetDto> cabinets =
        [
            new("10", "GAB-TRONCAL-NORTE", "Av. Arequipa 4120", "Splitter 1x8 primario, llave tipo B", -12.1198, -77.0298),
            new("11", "GAB-TRONCAL-SUR", "Av. Larco 780", "Empalme troncal 48 hilos", -12.1249, -77.0297)
        ];
        return Task.FromResult(cabinets);
    }

    public Task<IReadOnlyList<SmartOltOnuDto>> GetPaginatedOnusAsync(CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var onus = new List<SmartOltOnuDto>
        {
            BuildOnu("ONU-101-1", "HWTC4A1001", "Familia Morales", "Calle Berlín 214", "1", "OLT-NORTE-HUAWEI-01", "0", "1", "1", "101", "NAP-N01-A", 1, "PRC-00101", OnuStatus.Online, -18.4, -19.1, -12.1190, -77.0318, now.AddHours(-14)),
            BuildOnu("ONU-101-2", "HWTC4A1002", "Estudio Contable Vega", "Calle Berlín 230", "1", "OLT-NORTE-HUAWEI-01", "0", "1", "2", "101", "NAP-N01-A", 2, "PRC-00102", OnuStatus.Online, -19.8, -20.2, -12.1194, -77.0312, now.AddHours(-26)),
            BuildOnu("ONU-101-3", "HWTC4A1003", "Café Origen", "Av. Pardo 340", "1", "OLT-NORTE-HUAWEI-01", "0", "1", "3", "101", "NAP-N01-A", 3, "PRC-00103", OnuStatus.Online, -25.6, -26.1, -12.1188, -77.0310, now.AddHours(-5)),
            BuildOnu("ONU-101-4", "HWTC4A1004", "Clínica Dental Sol", "Av. Pardo 355", "1", "OLT-NORTE-HUAWEI-01", "0", "1", "4", "101", "NAP-N01-A", null, null, OnuStatus.Online, -21.0, -21.4, -12.1195, -77.0319, now.AddHours(-9)),
            BuildOnu("ONU-101-5", "HWTC4A1005", "Jorge Ramírez", "Calle Alcanfores 110", "1", "OLT-NORTE-HUAWEI-01", "0", "1", "5", "101", "NAP-N01-A", 5, "PRC-00105", OnuStatus.Online, -28.4, -28.9, -12.1191, -77.0309, now.AddMinutes(-42)),

            BuildOnu("ONU-102-1", "ZTEG9B2001", "Botica Central", "Av. Arequipa 4210", "1", "OLT-NORTE-HUAWEI-01", "0", "2", "1", "102", "NAP-N02-B", 1, "PRC-00201", OnuStatus.Online, -17.9, -18.3, -12.1206, -77.0287, now.AddDays(-2)),
            BuildOnu("ONU-102-2", "ZTEG9B2002", "Lucía Paredes", "Calle Elías Aguirre 144", "1", "OLT-NORTE-HUAWEI-01", "0", "2", "2", "102", "NAP-N02-B", 2, "PRC-00202", OnuStatus.Online, -18.5, -19.0, -12.1209, -77.0292, now.AddDays(-3)),
            BuildOnu("ONU-102-3", "ZTEG9B2003", "Taller Gráfico Sur", "Calle Elías Aguirre 160", "1", "OLT-NORTE-HUAWEI-01", "0", "2", "3", "102", "NAP-N02-B", 3, "PRC-00203", OnuStatus.Online, -20.1, -20.8, -12.1211, -77.0285, now.AddDays(-1)),
            BuildOnu("ONU-102-4", "ZTEG9B2004", "Panadería La Espiga", "Av. Arequipa 4240", "1", "OLT-NORTE-HUAWEI-01", "0", "2", "4", "102", "NAP-N02-B", 4, "PRC-00204", OnuStatus.Online, -22.3, -22.7, -12.1204, -77.0294, now.AddHours(-18)),
            BuildOnu("ONU-102-5", "ZTEG9B2005", "Carlos Mendoza", "Calle Bellavista 205", "1", "OLT-NORTE-HUAWEI-01", "0", "2", "5", "102", "NAP-N02-B", 5, "PRC-00205", OnuStatus.Online, -19.2, -19.6, -12.1207, -77.0282, now.AddHours(-30)),
            BuildOnu("ONU-102-6", "ZTEG9B2006", "Veterinaria Huellas", "Calle Bellavista 219", "1", "OLT-NORTE-HUAWEI-01", "0", "2", "6", "102", "NAP-N02-B", 6, "PRC-00206", OnuStatus.Online, -24.8, -25.1, -12.1212, -77.0291, now.AddHours(-11)),
            BuildOnu("ONU-102-7", "ZTEG9B2007", "Andrea Quispe", "Av. Pardo 502", "1", "OLT-NORTE-HUAWEI-01", "0", "2", "7", "102", "NAP-N02-B", 7, "PRC-00207", OnuStatus.Online, -20.9, -21.2, -12.1205, -77.0289, now.AddHours(-8)),
            BuildOnu("ONU-102-8", "ZTEG9B2008", "Coworking Miraflores", "Av. Pardo 518", "1", "OLT-NORTE-HUAWEI-01", "0", "2", "8", "102", "NAP-N02-B", 8, "PRC-00208", OnuStatus.Online, -19.7, -20.0, -12.1210, -77.0288, now.AddHours(-4)),

            BuildOnu("ONU-103-1", "HWTC4A3001", "Restaurante Brasa", "Calle Independencia 310", "1", "OLT-NORTE-HUAWEI-01", "0", "3", "1", "103", "NAP-N03-C", 1, "PRC-00301", OnuStatus.Online, -18.1, -18.7, -12.1180, -77.0265, now.AddHours(-20)),
            BuildOnu("ONU-103-2", "HWTC4A3002", "Sandra Villanueva", "Calle Independencia 325", "1", "OLT-NORTE-HUAWEI-01", "0", "3", "2", "103", "NAP-N03-C", 2, "PRC-00302", OnuStatus.Online, -21.4, -21.9, -12.1183, -77.0271, now.AddHours(-16)),

            BuildOnu("ONU-104-1", "HWTC4A4001", "Hotel Miramar", "Av. Larco 450", "1", "OLT-NORTE-HUAWEI-01", "1", "1", "1", "104", "NAP-C01-A", 1, "PRC-00401", OnuStatus.Los, null, null, -12.1227, -77.0306, now.AddMinutes(-12)),
            BuildOnu("ONU-104-2", "HWTC4A4002", "Óptica Visión Plus", "Av. Larco 462", "1", "OLT-NORTE-HUAWEI-01", "1", "1", "2", "104", "NAP-C01-A", 2, "PRC-00402", OnuStatus.Los, null, null, -12.1231, -77.0301, now.AddMinutes(-12)),
            BuildOnu("ONU-104-3", "HWTC4A4003", "Estudio Jurídico Paz", "Calle Schell 180", "1", "OLT-NORTE-HUAWEI-01", "1", "1", "3", "104", "NAP-C01-A", 3, "PRC-00403", OnuStatus.Los, null, null, -12.1228, -77.0309, now.AddMinutes(-12)),
            BuildOnu("ONU-104-4", "HWTC4A4004", "Librería El Virrey", "Calle Schell 194", "1", "OLT-NORTE-HUAWEI-01", "1", "1", "4", "104", "NAP-C01-A", 4, "PRC-00404", OnuStatus.Los, null, null, -12.1232, -77.0303, now.AddMinutes(-11)),
            BuildOnu("ONU-104-5", "HWTC4A4005", "Farmacia Vida", "Av. Larco 478", "1", "OLT-NORTE-HUAWEI-01", "1", "1", "5", "104", "NAP-C01-A", null, null, OnuStatus.Online, -23.1, -23.5, -12.1226, -77.0300, now.AddHours(-7)),

            BuildOnu("ONU-105-1", "ZTEG9B5001", "Banco Local Agencia", "Av. Benavides 610", "2", "OLT-SUR-ZTE-02", "0", "1", "1", "105", "NAP-C02-B", 1, "PRC-00501", OnuStatus.Online, -19.0, -19.5, -12.1242, -77.0274, now.AddDays(-5)),
            BuildOnu("ONU-105-2", "ZTEG9B5002", "Gimnasio Kinetic", "Av. Benavides 624", "2", "OLT-SUR-ZTE-02", "0", "1", "2", "105", "NAP-C02-B", 2, "PRC-00502", OnuStatus.Online, -20.5, -21.0, -12.1246, -77.0279, now.AddDays(-1)),
            BuildOnu("ONU-105-3", "ZTEG9B5003", "Consultorio Dr. Ríos", "Calle Alcanfores 480", "2", "OLT-SUR-ZTE-02", "0", "1", "3", "105", "NAP-C02-B", 4, "PRC-00503", OnuStatus.Online, -26.2, -26.8, -12.1241, -77.0278, now.AddHours(-15)),

            BuildOnu("ONU-106-1", "ZTEG9B6001", "Edificio Las Palmas 101", "Av. Benavides 812", "2", "OLT-SUR-ZTE-02", "0", "2", "1", "106", "NAP-C03-C", 1, "PRC-00601", OnuStatus.Online, -18.8, -19.2, -12.1217, -77.0249, now.AddHours(-22)),
            BuildOnu("ONU-106-2", "ZTEG9B6002", "Edificio Las Palmas 204", "Av. Benavides 812", "2", "OLT-SUR-ZTE-02", "0", "2", "2", "106", "NAP-C03-C", 2, "PRC-00602", OnuStatus.Online, -19.4, -19.9, -12.1220, -77.0253, now.AddHours(-22)),
            BuildOnu("ONU-106-3", "ZTEG9B6003", "Edificio Las Palmas 305", "Av. Benavides 812", "2", "OLT-SUR-ZTE-02", "0", "2", "3", "106", "NAP-C03-C", 3, "PRC-00603", OnuStatus.Online, -20.0, -20.5, -12.1218, -77.0250, now.AddHours(-19)),

            BuildOnu("ONU-107-1", "ZTEG9B7001", "Condominio Mar 1A", "Malecón 28 de Julio 310", "2", "OLT-SUR-ZTE-02", "0", "3", "1", "107", "NAP-S01-A", 1, "PRC-00701", OnuStatus.PowerFail, null, null, -12.1260, -77.0324, now.AddMinutes(-24)),
            BuildOnu("ONU-107-2", "ZTEG9B7002", "Condominio Mar 2B", "Malecón 28 de Julio 310", "2", "OLT-SUR-ZTE-02", "0", "3", "2", "107", "NAP-S01-A", 2, "PRC-00702", OnuStatus.PowerFail, null, null, -12.1263, -77.0320, now.AddMinutes(-24)),
            BuildOnu("ONU-107-3", "ZTEG9B7003", "Condominio Mar 3C", "Malecón 28 de Julio 310", "2", "OLT-SUR-ZTE-02", "0", "3", "3", "107", "NAP-S01-A", 3, "PRC-00703", OnuStatus.PowerFail, null, null, -12.1259, -77.0321, now.AddMinutes(-23)),

            BuildOnu("ONU-108-1", "ZTEG9B8001", "Ferretería El Roble", "Av. 28 de Julio 540", "2", "OLT-SUR-ZTE-02", "0", "4", "1", "108", "NAP-S02-B", 1, "PRC-00801", OnuStatus.Online, -19.1, -19.6, -12.1271, -77.0291, now.AddDays(-4)),
            BuildOnu("ONU-108-2", "ZTEG9B8002", "Martín Salazar", "Av. 28 de Julio 556", "2", "OLT-SUR-ZTE-02", "0", "4", "2", "108", "NAP-S02-B", 2, "PRC-00802", OnuStatus.Online, -22.8, -23.1, -12.1275, -77.0296, now.AddDays(-2)),

            BuildOnu("ONU-109-1", "ZTEG9B9001", "Bodega Don Pepe", "Av. Reducto 910", "2", "OLT-SUR-ZTE-02", "0", "5", "1", "109", "NAP-S03-C", 1, "PRC-00901", OnuStatus.Online, -18.2, -18.8, -12.1253, -77.0240, now.AddDays(-1))
        };

        return Task.FromResult<IReadOnlyList<SmartOltOnuDto>>(onus);
    }

    public Task<SmartOltLiveSignalDto> QueryLiveOnuSignalAsync(string onuExternalId, CancellationToken ct)
    {
        var jitter = Random.Shared.NextDouble() * 1.4 - 0.7;
        var s1310 = Math.Round(-19.5 + jitter, 2);
        var s1490 = Math.Round(-20.1 + jitter, 2);
        return Task.FromResult(new SmartOltLiveSignalDto(
            onuExternalId,
            OnuStatus.Online,
            s1310,
            s1490,
            DateTime.UtcNow));
    }

    public Task<IReadOnlyList<SmartOltOutagePonDto>> GetOutagePonsAsync(string? oltId, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<SmartOltOutagePonDto>>([]);

    public Task<SmartOltEventStreamUrlDto?> GetEventStreamUrlAsync(CancellationToken ct) =>
        Task.FromResult<SmartOltEventStreamUrlDto?>(null);

    public Task<SmartOltConnectionTestDto> TestConnectionAsync(string baseUrl, string apiKey, CancellationToken ct) =>
        Task.FromResult(new SmartOltConnectionTestDto(
            true,
            3,
            1,
            18,
            $"Modo simulación activo para {baseUrl}: 3 OLTs mock disponibles."));

    private static SmartOltOnuDto BuildOnu(
        string externalId,
        string serialNumber,
        string customerName,
        string address,
        string oltId,
        string oltName,
        string board,
        string port,
        string onuIndex,
        string odbId,
        string odbName,
        int? odbPort,
        string? sealNumber,
        OnuStatus status,
        double? s1310,
        double? s1490,
        double lat,
        double lng,
        DateTime lastChange)
    {
        return new SmartOltOnuDto(
            externalId,
            serialNumber,
            customerName,
            address,
            oltId,
            oltName,
            board,
            port,
            onuIndex,
            odbId,
            odbName,
            odbPort,
            sealNumber,
            status,
            s1310,
            s1490,
            lat,
            lng,
            lastChange);
    }
}
