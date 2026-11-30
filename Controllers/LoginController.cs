using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProjetoBibliotecMVC.Data;
using ProjetoBibliotecMVC.Models;
using ProjetoBibliotecMVC.ViewModels;

namespace ProjetoBibliotecMVC.Controllers;

public class LoginController : Controller
{
    // RECEVENDO DEPENDÊNCIAS (registradas na program)
    private readonly AppDbContext _context; // permite consultar e manipular dados do banco
    private readonly IPasswordHasher<Usuario> _passwordHasher; // permite gerar e validar o hash das senhas

    public LoginController(AppDbContext context, IPasswordHasher<Usuario> passwordHasher)
    {
        _context = context;
        _passwordHasher = passwordHasher;
    }

    // Exibe a tela de login
    [HttpGet]
    public IActionResult Index()
    {
        return View();
    }

    // Recebe os dados enviados pelo formulário
    [HttpPost]
    public async Task<IActionResult> Index(LoginViewModel model)
    {
        if (!ModelState.IsValid) // Verifica se os dados recebidods atendem as regras de validação
            return View(model);

        // Busca um usuáro pelo e-mail informado e verifica se ele não está excludo
        // se não encontrar nenhu, usuário ou estiver excluído -> retorna null
        Usuario usuario = await _context.Usuario.FirstOrDefaultAsync(u => u.Email == model.Email && u.Excluido == false);

        if (usuario == null)
        {
            ModelState.AddModelError("", "E-mail ou senha inválidos.");
            return View(model);
        }

        // Verifica se a senha informada corresponde ao hash armazenado.
        // o método recebe 3 parâmetros
        var resultadoSenha = _passwordHasher.VerifyHashedPassword(
            usuario,            // objeto que representa o usuário encontrado no banco.
            usuario.Senha,      // hash da senha armazenada no banco de dados.
            model.Senha         // senha digitada pelo usuário no formulário de login.
        );

        // Verifica se a senha está incorreta
        if (resultadoSenha == PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError("", "E-mail ou senha inválidos.");
            return View(model);
        }

        // Verifica se a senha está correta, mas o hash precisa ser atualizado
        if (resultadoSenha == PasswordVerificationResult.Success)
        {
            // geraum novo hash da senha utilizando as configurações de segurança atuais.
            usuario.Senha = _passwordHasher.HashPassword(usuario, model.Senha);

            // salva o novo hash no banco de dados
            await _context.SaveChangesAsync();
        }

        // Verifica se o usuário está cadastrado como adm.
        // verifica dentro da tabela de adm se o usuário possui registro.
        // retorna true se existir pelo menos um registro que atende a condição informada. 
        bool administrador = await _context.Administrador.AnyAsync(a => a.IdAdministrador == usuario.IdUsuario);

        bool aluno = await _context.Aluno.AnyAsync(a => a.IdAluno == usuario.IdUsuario);

        string? tipoUsuario = administrador ? "Administrador" : aluno ? "Aluno" : null;

        // Cria uma lista de claims com as informações do usuário autenticado
        // claims -> são informações do usuário que permitem identificar e controlar o acessor
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, usuario.IdUsuario.ToString()), // ARmazena o id do usuário
            new Claim(ClaimTypes.Name, usuario.Nome), // armazena o nome do usuário
            new Claim(ClaimTypes.Email, usuario.Email), // armazena o email do usuário
            new Claim(ClaimTypes.Role, tipoUsuario) // armazena o tipo de usuário para controle de acesso
        };

        // cria a identidade do usuário utilizando as Claims
        // ClaimsIdentity -> como se fosse uma carteirinha de identificação do usuário dentro do sistema
        // cookies -> informa que estamos utilizando o tipo de autenticação por cookies
        var identidade = new ClaimsIdentity(
            claims,
            CookieAuthenticationDefaults.AuthenticationScheme
        );

        // representar o usuário autenticado
        var principal = new ClaimsPrincipal(identidade);

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal
        );

        return RedirectToAction("Index", "Home");
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(
            CookieAuthenticationDefaults.AuthenticationScheme
        );

        // redireciona o usuário para a tela de login
        return RedirectToAction("Index", "Login");
    }

    [HttpGet]
    public IActionResult AcessoNegado()
    {
        return View();
    }
}
