using APICatalogo.Models;
using APICatalogo.Pagination;

namespace APICatalogo.Interface;

public interface ICategoriaRepository : IRepository<Categoria>
{
    public Task <PagedList<Categoria>> GetCategoriasAsync(CategoriasParameters categoriasParameters);
    public Task <PagedList<Categoria>> GetCategoriasFiltroNomeAsync(CategoriasFiltroNome categoriasFiltroNome);
    public Task<IEnumerable<Categoria>> GetCategoriasProdutosAsync();

}
