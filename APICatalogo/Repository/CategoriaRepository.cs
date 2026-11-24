using APICatalogo.Data;
using APICatalogo.Interface;
using APICatalogo.Models;
using APICatalogo.Pagination;
using Microsoft.EntityFrameworkCore;

namespace APICatalogo.Repository;

public class CategoriaRepository : Repository<Categoria>, ICategoriaRepository
{
    public CategoriaRepository(AppDataContext context) : base(context)
    {
    }

    public async Task<PagedList<Categoria>> GetCategoriasAsync(CategoriasParameters categoriasParameters)
    {
        var categorias = await GetAllAsync();
        
        var categoriasOrdernadas= categorias.OrderBy(c => c.CategoriaId).AsQueryable();

        var resultado = PagedList<Categoria>.ToPagedList(categoriasOrdernadas, categoriasParameters.PageNumber, categoriasParameters.PageSize);

        return resultado;
    }

    public async Task<PagedList<Categoria>> GetCategoriasFiltroNomeAsync(CategoriasFiltroNome categoriasFiltroNome)
    {
        var categorias = await GetAllAsync();
        
        if (!string.IsNullOrWhiteSpace(categoriasFiltroNome.Nome))
            categorias = categorias.Where(c => c.Nome.Contains(categoriasFiltroNome.Nome));

        var categoriasFiltradas = PagedList<Categoria>.ToPagedList(categorias.AsQueryable(), categoriasFiltroNome.PageNumber, categoriasFiltroNome.PageSize);
        return categoriasFiltradas;
    }

    public async Task<IEnumerable<Categoria>> GetCategoriasProdutosAsync()
    {
        return await _context.Categorias
            .Include(p => p.Produtos)
            .AsNoTracking()
            .ToListAsync();
    }

}
