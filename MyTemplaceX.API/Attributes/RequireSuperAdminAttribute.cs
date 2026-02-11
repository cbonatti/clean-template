namespace MyTemplaceX.API.Attributes;

/// <summary>
/// Atributo que requer que o usuário seja super admin
/// O AuthorizationMiddleware customizado verifica este atributo, então não precisamos de Policy
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
public class RequireSuperAdminAttribute : Attribute
{
}

