using APICatalogo.Models;
using APICatalogo.Pagination;

namespace APICatalogo.Interface;

public interface IProdutoRepository : IRepository<Produto>
{
    Task <PagedList<Produto>> GetProdutosAsync(ProdutoParameters produtoParameters);
    Task<PagedList<Produto>> GetProdutosFiltroPreco(ProdutoFiltroPreco produtoFiltroPreco);
}
