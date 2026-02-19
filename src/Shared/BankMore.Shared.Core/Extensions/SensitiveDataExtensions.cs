using System.Text.RegularExpressions;

namespace BankMore.Shared.Core.Extensions;

/// <summary>
/// Extensões para proteção de dados sensíveis em logs e exposição
/// </summary>
public static class SensitiveDataExtensions
{
    /// <summary>
    /// Mascara um CPF para exibição segura em logs
    /// </summary>
    /// <param name="cpf">CPF a ser mascarado</param>
    /// <returns>CPF mascarado no formato 123.***.***-89</returns>
    public static string MaskCpf(this string cpf)
    {
        if (string.IsNullOrWhiteSpace(cpf))
            return "***";

        // Remove formatação se houver
        var cleanCpf = Regex.Replace(cpf, @"[^\d]", "");

        if (cleanCpf.Length != 11)
            return "***";

        // Formato: 123.***.***-89 (mostra apenas 3 primeiros e 2 últimos dígitos)
        return $"{cleanCpf.Substring(0, 3)}.***.***-{cleanCpf.Substring(9, 2)}";
    }

    /// <summary>
    /// Mascara um número de conta para exibição segura
    /// </summary>
    /// <param name="numeroConta">Número da conta</param>
    /// <returns>Número mascarado</returns>
    public static string MaskAccountNumber(this string numeroConta)
    {
        if (string.IsNullOrWhiteSpace(numeroConta))
            return "***";

        if (numeroConta.Length <= 4)
            return new string('*', numeroConta.Length);

        // Mostra apenas os 4 últimos dígitos
        return $"****{numeroConta.Substring(numeroConta.Length - 4)}";
    }

    /// <summary>
    /// Mascara dados sensíveis em objetos para logging
    /// </summary>
    public static class MaskedLogData
    {
        public static string ForCpf(string cpf) => cpf.MaskCpf();
        public static string ForAccount(string account) => account.MaskAccountNumber();
        
        /// <summary>
        /// Cria objeto anônimo para log com CPF mascarado
        /// </summary>
        public static object CreateSafeLogObject(string cpf, string nome, int numeroConta)
        {
            return new
            {
                CpfMasked = cpf.MaskCpf(),
                Nome = nome,
                NumeroConta = numeroConta
            };
        }
    }
}
