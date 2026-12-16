namespace Hotel.Domain.Ports.Documents;

/// <summary>One good row of a room type CSV file, with the line it came from.</summary>
public record CsvRoomTypeRow(int Line, string Name, string Description, decimal Price, int Capacity);

/// <summary>What a room type CSV file contained: the rows that parsed, and the lines that did not.</summary>
public record CsvRoomTypeFile(IReadOnlyList<CsvRoomTypeRow> Rows, IReadOnlyList<string> Errors);

/// <summary>Reads the room type CSV format. Parsing is an adapter's job; the rules stay in the use case.</summary>
// PORT (outbound): the domain says what it needs; an adapter in Hotel.Infrastructure provides it.
public interface IRoomTypeCsvReader
{
    CsvRoomTypeFile Read(string csv);
}
