using Proyecto.Core.Entidades;
namespace Proyecto.Core.Repositorios;

public interface IOrdenRepository
{
    IEnumerable<Orden> GetAll();
    Orden? GetById(int idOrden);
    void Add(Orden orden);
    void Update(Orden orden);
    string? Pagar(int idOrden);

    bool Cancelar(int idOrden);
}

