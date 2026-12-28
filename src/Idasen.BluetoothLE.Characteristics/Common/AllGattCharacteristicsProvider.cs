using System.Reflection;
using Autofac.Extras.DynamicProxy;
using CsvHelper;
using Idasen.Aop.Aspects;
using Idasen.BluetoothLE.Characteristics.Interfaces.Common;
using Idasen.BluetoothLE.Core;

namespace Idasen.BluetoothLE.Characteristics.Common;

[Intercept(typeof(LogAspect))]
public sealed class AllGattCharacteristicsProvider
    : IAllGattCharacteristicsProvider
{
    internal const string Filename = "OfficialGattCharacteristics.txt";

    private readonly Dictionary<string, Guid> _descriptionToUuid = new();
    private readonly Dictionary<Guid, string> _uuidToDescription = new();

    public AllGattCharacteristicsProvider()
    {
        OfficialGattCharacteristics = GetType().Namespace +
                                      "." +
                                      Filename;

        Populate(ReadCsvFile());
    }

    internal AllGattCharacteristicsProvider(IEnumerable<CsvGattCharacteristic> records)
    {
        ArgumentNullException.ThrowIfNull(records);

        OfficialGattCharacteristics = GetType().Namespace +
                                      "." +
                                      Filename;

        Populate(records);
    }

    public string OfficialGattCharacteristics { get; }

    public bool TryGetDescription(Guid uuid,
                                    out string description)
    {
        var success = _uuidToDescription.TryGetValue(uuid,
                                                       out var tempDescription);

        description = tempDescription ?? string.Empty;

        return success;
    }

    public bool TryGetUuid(string description,
                             out Guid uuid)
    {
        return _descriptionToUuid.TryGetValue(description,
                                                out uuid);
    }

    private void Populate(IEnumerable<CsvGattCharacteristic> records)
    {
        foreach (var record in records)
        {
            var uuid = Guid.Parse(record.Uuid);

            if (!_uuidToDescription.TryAdd(uuid, record.Name))
                throw new InvalidDataException($"Duplicate GATT characteristic UUID '{uuid}' in {OfficialGattCharacteristics}.");

            if (!_descriptionToUuid.TryAdd(record.Name, uuid))
                throw new InvalidDataException($"Duplicate GATT characteristic name '{record.Name}' in {OfficialGattCharacteristics}.");
        }
    }

    private CsvGattCharacteristic[] ReadCsvFile()
    {
        var stream = Assembly.GetExecutingAssembly()
                             .GetManifestResourceStream(OfficialGattCharacteristics);

        if (stream == null)
            throw new ResourceNotFoundException(OfficialGattCharacteristics,
                                                  $"Can't find resource {OfficialGattCharacteristics}");

        using var reader = new StreamReader(stream);

        var options = new CsvReaderOptions {
            Separator = ',',
            HasHeader = true
        };

        using var csv = CsvReader.Create(reader,
                                         options);

        var readCsvFile = csv.GetRecords<CsvGattCharacteristic>()
                             .ToArray();

        return readCsvFile;
    }
}
