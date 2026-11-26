using Microsoft.AspNetCore.Mvc;
using ProjetoBibliotecMVC.ViewModels;

namespace ProjetoBibliotecMVC.Controllers;

public class LoginController : Controller
{
    // Exibe a tela de login
    [HttpGet]
    public IActionResult Index()
    {
        return View();
    }

    // Recebe os dados enviados pelo formulário
    [HttpPost]
    public IActionResult Index(LoginViewModel model)
    {
        if (!ModelState.IsValid) // Verifica se os dados recebidods atendem as regras de validação
            return View(model);
        
        // mensagem temporária para testar o recebimento de dados
        ModelState.AddModelError("", "Autenticação ainda não implementada");

        return View(model);
    }
}