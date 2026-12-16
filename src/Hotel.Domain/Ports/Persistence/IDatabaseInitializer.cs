namespace Hotel.Domain.Ports.Persistence;

/// Creates the schema and the demo data on first run. The screens ask for this instead of
/// touching a DbContext, so the presentation projects never see Entity Framework.
// PORT (outbound): the domain says what it needs; an adapter in Hotel.Infrastructure provides it.
public interface IDatabaseInitializer
{
    void Initialize();
}
