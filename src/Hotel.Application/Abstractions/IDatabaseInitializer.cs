namespace Hotel.Application.Abstractions;

/// Creates the schema and the demo data on first run. The screens ask for this instead of
/// touching a DbContext, so the presentation projects never see Entity Framework.
public interface IDatabaseInitializer
{
    void Initialize();
}
