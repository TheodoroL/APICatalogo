using System.Text;
using System.Text.Json.Serialization;
using APICatalogo.Data;
using APICatalogo.Extensions;
using APICatalogo.Filters;
using APICatalogo.Interface;
using APICatalogo.Loggin;
using APICatalogo.Mapping;
using APICatalogo.Models;
using APICatalogo.Repository;
using APICatalogo.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "APICatalogo", Version = "v1" });

    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.ApiKey,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Informe apenas o token JWT. O prefixo \"Bearer\" é adicionado automaticamente."
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

// Adicionando o CustomLoggerProvider com configura��o personalizada
builder.Logging.AddProvider(new CustomLoggerProvider(new CustomLoggerProviderConfiguration()
{
    LogLevel = LogLevel.Information,
}));

builder.Services.AddControllers().AddJsonOptions(options =>
{
    options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
});

builder.Services.AddIdentity<ApplicationUser, IdentityRole>()
    .AddEntityFrameworkStores<AppDataContext>()
    .AddDefaultTokenProviders();

// Auth JWT deve ser registrada DEPOIS do AddIdentity:
// o AddIdentity define os esquemas padrão como cookie (Identity.Application) e,
// se registrado por último, sobrescreve os defaults do JWT Bearer.
var secret = builder.Configuration["JWT:SecretKey"] ?? throw new ArgumentNullException("JWT:SecretKey");

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
}).AddJwtBearer(options =>
    {
        options.SaveToken = true;
        options.RequireHttpsMetadata = false; // quando for para produção, colocar essa opção como verdadeiro
        options.TokenValidationParameters = new TokenValidationParameters()
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ClockSkew = TimeSpan.Zero,
            ValidAudience = builder.Configuration["JWT:ValidAudience"],
            ValidIssuer = builder.Configuration["JWT:ValidIssuer"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret)),
        };
    }
    );
builder.Services.AddAuthorization(options =>
{
    /*
     * RequireRole - Exige que o usuário tenha uma determinada Role/Perfil para acessar um recurso protegido
     * RequireClaim - Exige que o usuário tenha uma Claim especifica para acessar um recurso protegido
     * Require - Permite definir uma expressão lambda  e com uma condição customizada para autorização
     */
    options.AddPolicy("AdminOnly", policy=> policy.RequireRole("Admin"));
    options.AddPolicy("SuperAdminOnly", policy=> policy.RequireRole("Admin").RequireClaim("id", "user"));
    options.AddPolicy("UserOnly", policy=> policy.RequireRole("User"));
    options.AddPolicy("ExclusiveOnly", policy=> 
        policy.RequireAssertion(context=>
            context.User.HasClaim(claim=> 
                claim is { Type: "id", Value: "user" } || context.User.IsInRole("SuperAdmin")
            )
        )
    );
});

var mysqlConnection = builder.Configuration.GetConnectionString("DefaultConnection")!;

builder.Services.AddDbContext<AppDataContext>(options =>
{
    options.UseMySQL(mysqlConnection);
});


builder.Services.AddTransient<IMeuServicoe, MeuServico>();
builder.Services.AddScoped<ApiLoggingFilter>();
builder.Services.AddScoped<ICategoriaRepository, CategoriaRepository>();
builder.Services.AddScoped<IProdutoRepository, ProdutoRepository>();
builder.Services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddScoped<ITokenService, TokenService>();

builder.Services.AddAutoMapper(cfg =>
{
    cfg.AddProfile<ProdutoDTOAutoMappingProfile>();
});

builder.Services.AddControllers(options =>
{
    options.Filters.Add(typeof(ApiExceptionFIlter));
}).AddJsonOptions(options =>
{
    options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
}).AddNewtonsoftJson();



var app = builder.Build();


// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
    app.ConfigureExceptionHandler();
}


app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
