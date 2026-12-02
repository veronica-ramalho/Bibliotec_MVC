using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Internal;
using ProjetoBibliotecMVC.Data;
using ProjetoBibliotecMVC.Models;
using ProjetoBibliotecMVC.ViewModels;

namespace ProjetoBibliotecMVC.Controllers;

[Authorize(Roles = "Administrador")]

public class UsuarioController : Controller
{
    private readonly AppDbContext _context;
    // Permite acssar as informações do ambiente da aplicação, como o caminho da pasta wwwroot
    private readonly IWebHostEnvironment _environment;
    private readonly IPasswordHasher<Usuario> _passwordHasher;

    public UsuarioController(AppDbContext context, IWebHostEnvironment environment, IPasswordHasher<Usuario> passwordHasher)
    {
        _context = context;
        _environment = environment;
        _passwordHasher = passwordHasher;
    }


    // Carrega os cursos cadastrados no bancco de dados
    // ViewBag -> Utiliza tipagem dinamica, permitindo criar e acessar as propriedades sem precisa realizar uma conversão explícita de tipo
    private async Task CarregarCursos()
    {
        ViewBag.Cursos = await _context.Curso
            .OrderBy(c => c.Nome)
            .ToListAsync();
    }

    [HttpGet]
    public async Task<IActionResult> Cadastrar()
    {
        await CarregarCursos(); // Carrega cursos cadastrados

        // retorna a view com uma viewmodel vazia
        // por boas práticas, é legal retornar a ViewModel para garantir que o model seja inicializado
        return View(new CadastrarUsuarioViewModel());
    }

    [HttpPost]
    public async Task<IActionResult> Cadastrar(CadastrarUsuarioViewModel model)
    {
        if (model.TipoUsuario != "Aluno" && model.TipoUsuario != "Administrador")
            ModelState.AddModelError("TipoUsuario", "Tipo de usuário inválido.");

        bool emailExiste = await _context.Usuario.AnyAsync(U => U.Email == model.Email);

        if (emailExiste)
            ModelState.AddModelError("Email", "Este e-mail já está cadastrado.");

        // VAlida campos específicos de aluno
        if (model.TipoUsuario == "Aluno")
        {
            // valida se o campo está vazio ou se possui espaços em brabncos
            if (string.IsNullOrWhiteSpace(model.Matricula))
                ModelState.AddModelError("Matrícula", "Informe a matrícula");
            else
            {
                bool matriculaExiste = await _context.Aluno.AnyAsync(a => a.Matricula == model.Matricula);

                if (matriculaExiste)
                {
                    ModelState.AddModelError("Matrícula", "Está matrícula já existe");
                }
            }

            if (!model.DataNascimento.HasValue)
                ModelState.AddModelError("DataNascimento", "Informe a data de nascimento.");
            else if (model.DataNascimento.Value >= DateOnly.FromDateTime(DateTime.Today))
            {
                ModelState.AddModelError("DataNascimento", "Data de nascimento inválida.");
            }

            bool cursoExiste = await _context.Curso.AnyAsync(c => c.IdCurso == model.IdCurso);

            if (!cursoExiste)
            {
                ModelState.AddModelError("IdCurso", "Selecione um curso válido.");
            }
        }

        // Valida os campos específicos do administrador
        if (model.TipoUsuario == "Administrador")
        {
            if (string.IsNullOrWhiteSpace(model.NIF))
                ModelState.AddModelError("NIF", "Informe o NIF");
            else
            {
                bool nifExiste = await _context.Administrador.AnyAsync(a => a.NIF == model.NIF);

                if (nifExiste)
                {
                    ModelState.AddModelError("NIF", "Este NIF já está cadastrado");
                }
            }
        }

        // Verifica a extensão da imagem
        if (model.Foto != null)
        {
            // obtém a extensão do arquivo e converte para letras minúsculas
            var extensao = Path.GetExtension(model.Foto.FileName).ToLower();
            string[] extensoesPermitidas = { ".jpg", ".jpeg", ".png", ".webp" };

            // Verifica se a extensão do arquivo está entre as permitidas
            // Contains(extensao) -> verifica se determinado valor está dentro do array e vai retornar true ou false
            if (!extensoesPermitidas.Contains(extensao))
            {
                ModelState.AddModelError("Foto", "Formato de imagem inválido.");
            }
        }

        // Verifica se existe erros de validação
        if (!ModelState.IsValid)
        {
            // Temos que carregar os cursos novamente, pois o viewbag não mantém os dados entre as requisições
            // para preencher o select novamente, precisamos chamar CarregarCursos()
            await CarregarCursos();
            return View(model);
        }

        Usuario usuario = new Usuario
        {
            Nome = model.Nome,
            Email = model.Email,
            DataCadastro = DateTime.Now,
            Excluido = false
        };

        // Gera o hash da senha
        usuario.Senha = _passwordHasher.HashPassword(usuario, model.Senha);

        if (model.Foto != null)
        {
            // wwwroot/imgs/usuarios
            // Define a pasta onde as fotos serão armazenadas
            // _environment.WebRootPath: retorna o caminho físico da pasta wwwroot
            // Path.Combine(): combina as partes do caminho, utilizando separadores do sistema operacional
            // "imgs", "usuarios": são as subpastas onde as imagens serão armazenadas
            var pasta = Path.Combine(_environment.WebRootPath, "imgs", "usuarios");

            Directory.CreateDirectory(pasta); // Cria a pasta caso ela não exista

            // Obtém a extensão a imagem que já validamos
            var extensao = Path.GetExtension(model.Foto.FileName).ToLower();

            // cria um número aleatorio que não se repete
            var nomeArquivo = Guid.NewGuid().ToString() + extensao;

            // Monta o caminho completo do arquivo
            var caminho = Path.Combine(pasta, nomeArquivo);

            // Salva a imagem
            // FileStream() -> classe utilizada para realizar operações de leitura e escrita em arquivos
            // FileMode.Create -> cria um novo arquivo ou sobrescreve um arquivo existente
            using (var stream = new FileStream(caminho, FileMode.Create))
            {
                // CopyToAsync(stream) -> copia o conteúdo da foto que o usuário enviou (model.Foto) enviando para o arquivo
                await model.Foto.CopyToAsync(stream);
            }

            // Define o caminho da foto no banco de dados
            usuario.CaminhoFoto = "/imgs/usuarios/" + nomeArquivo;
        }

        // Adiciona o usuário ao contexto
        _context.Usuario.Add(usuario);

        // Cria o registro específico do aluno
        if (model.TipoUsuario == "Aluno")
        {
            Aluno aluno = new Aluno
            {
                IdAlunoNavigation = usuario,
                Matricula = model.Matricula!,
                Celular = model.Celular,
                DataNascimento = model.DataNascimento!.Value,
                IdCurso = model.IdCurso!.Value,
                EmailVerificado = false
            };

            _context.Aluno.Add(aluno);
        }

        if (model.TipoUsuario == "Administrador")
        {
            Administrador administrador = new Administrador
            {
                IdAdministradorNavigation = usuario,
                NIF = model.NIF!,
                NivelAcesso = 1
            };

            _context.Administrador.Add(administrador);
        }

        // Salva o usuário e seu respectivo perfil (adm ou aluno)
        await _context.SaveChangesAsync();

        // Armazena uma mensagem temporária de sucesso
        // podemos estilizar depois
        TempData["Sucesso"] = "Usuário cadastrado com sucesso";

        return RedirectToAction("Index");
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? busca, int? idCurso, string? tipoUsuario, bool? excluido)
    {
        // Cria a consulta dos usuários e seus relacionamentos (JOIN)
        var consulta = _context.Usuario
        // Carrega os dados do aluno e do curso associado a ele
        // Include: carrega um relacionamento direto da entidade principal (Usuario)
            .Include(u => u.Aluno)
        // ThenInclude: carrega um relacionamento direto da entidade incluida anteriormente (Aluno)
                .ThenInclude(a => a!.IdCursoNavigation)
            .Include(u => u.Administrador)
            // AsQueryable: Permite consttruir a consulta antes de execultá-la
            // possibilita adicionar filtros, odenações e outras condições antes de busca no banco de dados
            .AsQueryable();

        // se existir alguma coisa na busca, vai procurar por email, nome ou curso
        if (!string.IsNullOrWhiteSpace(busca))
        {
            consulta = consulta.Where(u =>
                    u.Nome.Contains(busca) ||
                    u.Email.Contains(busca) ||
                (u.Aluno != null &&
                u.Aluno.IdCursoNavigation.Nome.Contains(busca))
            );
        }

        // Filtra pelo curso selecionado
        if (idCurso.HasValue)
        {
            consulta = consulta.Where(u =>
                u.Aluno != null &&
                u.Aluno.IdCurso == idCurso.Value
            );
        }

        // Filtra pelo tipo de usuario
        if (tipoUsuario == "Aluno")
        {
            consulta = consulta.Where(u => u.Aluno != null);
        }
        else if (tipoUsuario == "Administrador")
        {
            consulta = consulta.Where(u => u.Administrador != null);
        }

        // Filtra pelo status do usuario
        if (excluido.HasValue)
        {
            consulta = consulta.Where(u => u.Excluido == excluido.Value);
        }

        // Carrega os cursos disponíveis para o filtro
        await CarregarCursos();

        // Mantém os valores preenchidos nos campos de busca e filtros
        ViewBag.Busca = busca;
        ViewBag.IdCurso = idCurso;
        ViewBag.TipoUsuario = tipoUsuario;
        ViewBag.Excluido = excluido;

        // executa a consulta e ordena os usuários pelo nome
        var usuarios = await consulta
            .OrderBy(u => u.Nome)
            .ToListAsync();

        return View(usuarios); // retorna a visualização da Index (listagem de usuários), com os usuários encontrados
    }
}