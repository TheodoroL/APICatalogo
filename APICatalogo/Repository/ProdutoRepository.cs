using APICatalogo.Data;
using APICatalogo.Interface;
using APICatalogo.Models;
using APICatalogo.Pagination;

namespace APICatalogo.Repository;

public class ProdutoRepository : Repository<Produto>, IProdutoRepository

{
    public ProdutoRepository(AppDataContext context) : base(context)
    {

    }

    public async Task <PagedList<Produto>> GetProdutosAsync(ProdutoParameters produtoParameters)
    {
        var produtos = await GetAllAsync();
        
        var produtosOrdenados = produtos.OrderBy(p => p.ProdutoId).AsQueryable();

        var resultado = PagedList<Produto>.ToPagedList(produtosOrdenados, produtoParameters.PageNumber, produtoParameters.PageSize);

        return resultado;
    }

    public async Task<PagedList<Produto>> GetProdutosFiltroPreco(ProdutoFiltroPreco produtoFiltroPreco)
    {
        var produtos = await GetAllAsync();

        if (!produtoFiltroPreco.Preco.HasValue && string.IsNullOrEmpty(produtoFiltroPreco.PrecoCriterio))
            throw new NotImplementedException();


        if (produtoFiltroPreco.PrecoCriterio.Equals("maior", StringComparison.OrdinalIgnoreCase))
            produtos = produtos.Where(p => p.Preco > produtoFiltroPreco.Preco);

        else if (produtoFiltroPreco.PrecoCriterio.Equals("menor", StringComparison.OrdinalIgnoreCase))
            produtos = produtos.Where(p => p.Preco < produtoFiltroPreco.Preco);

        else if (produtoFiltroPreco.PrecoCriterio.Equals("igual", StringComparison.OrdinalIgnoreCase))
            produtos = produtos.Where(p => p.Preco == produtoFiltroPreco.Preco);


        var produtosOrdenados = PagedList<Produto>.ToPagedList(produtos.AsQueryable(), produtoFiltroPreco.PageNumber, produtoFiltroPreco.PageSize);

        return produtosOrdenados;
    }
}
