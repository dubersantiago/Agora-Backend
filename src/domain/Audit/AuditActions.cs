namespace domain.Audit;

/// <summary>Códigos de acción de la bitácora (R-AUD-03, BE-02 D-02).</summary>
public static class AuditActions
{
    public const string ProductCreated = "PRODUCTO_CREADO";
    public const string PriceChanged = "PRECIO_CAMBIADO";
    public const string ProductActivated = "PRODUCTO_ACTIVADO";
    public const string ProductDeactivated = "PRODUCTO_DESACTIVADO";
    public const string ProductEdited = "PRODUCTO_EDITADO";
    public const string UserCreated = "USUARIO_CREADO";
    public const string UserActivated = "USUARIO_ACTIVADO";
    public const string UserDeactivated = "USUARIO_DESACTIVADO";
    public const string RoleChanged = "ROL_CAMBIADO";
    public const string PasswordChanged = "CLAVE_CAMBIADA";
    public const string ProductDeleted = "PRODUCTO_ELIMINADO";
}
