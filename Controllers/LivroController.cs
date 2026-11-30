using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProjetoBibliotecMVC.Data;
using ProjetoBibliotecMVC.Models;

namespace ProjetoBibliotecMVC.Controllers;

[Authorize(Roles = "Administrador, Aluno")]
public class LivroController : Controller
{
    private readonly AppDbContext _context;

    public LivroController(AppDbContext context)
    {
        _context = context;
    }

    // Lista os livros cadastrados no banco de dados
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        // quando temos Navigation -> retornamos um objeto completo daquela classe
        List<Livro> livros = await _context.Livro
            .Include(l => l.IdAutorNavigation)
            .Include(l => l.IdStatusNavigation)
            .Include(l => l.IdCategoria)
            .OrderBy(l => l.Titulo)
            .ToListAsync();

            if (User.IsInRole("Administrador"))
            {
                // retorna a view de listagem de livros para adm enviando as inofrmações do livro
                return View("ListagemAdministrador", livros);
            }

            // retorna a View de listagem de aluno enviando a lista de livros 
            return View("ListagemAluno", livros);
    }
}