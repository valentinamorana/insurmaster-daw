namespace CotizadorSeguros.Entity
{
    public class LoginResult
    {
        public bool Ok { get; private set; }
        public Usuario Usuario { get; private set; }
        public string ErrorMessage { get; private set; }

        public static LoginResult Success(Usuario u) =>
            new LoginResult { Ok = true, Usuario = u };

        public static LoginResult Fail(string mensaje) =>
            new LoginResult { Ok = false, ErrorMessage = mensaje };
    }
}
