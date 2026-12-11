using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;
using GitSynchron.Core.Abstractions.Accounts;
using FILETIME = System.Runtime.InteropServices.ComTypes.FILETIME;

namespace GitSynchron.Infrastructure.Secrets;

/// <summary>
/// Хранит токены в Диспетчере учётных данных Windows (Windows Credential Manager).
/// Windows шифрует эти записи ключом пользователя, их видно в «Панель управления →
/// Диспетчер учётных данных → Учётные данные Windows» под именем <c>GitSynchron:логин</c>.
/// Вызовы идут напрямую в системную библиотеку <c>advapi32.dll</c> через P/Invoke, без NuGet-пакетов.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class WindowsCredentialTokenStore : ITokenStore
{
    /// <summary>Начало имени записи в Credential Manager.</summary>
    public const string TargetPrefix = "GitSynchron:";

    private const uint CredTypeGeneric = 1;          // CRED_TYPE_GENERIC: обычная «общая» запись
    private const uint CredPersistLocalMachine = 2;  // CRED_PERSIST_LOCAL_MACHINE: хранить после перезагрузки
    private const int ErrorNotFound = 1168;          // ERROR_NOT_FOUND: записи нет

    /// <inheritdoc />
    public bool IsSupported => true;

    /// <summary>Имя записи для логина, например <c>GitSynchron:Yezhidze</c>.</summary>
    /// <param name="login">Логин GitHub.</param>
    public static string TargetName(string login) => TargetPrefix + login.Trim().ToLowerInvariant();

    /// <inheritdoc />
    public Task SaveTokenAsync(string login, string token, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(login);
        ArgumentException.ThrowIfNullOrWhiteSpace(token);

        // Credential Manager принято заполнять строкой в UTF-16 (так делает и сама Windows).
        byte[] blob = Encoding.Unicode.GetBytes(token.Trim());
        IntPtr blobPtr = Marshal.AllocHGlobal(blob.Length);
        try
        {
            Marshal.Copy(blob, 0, blobPtr, blob.Length);
            var credential = new CREDENTIAL
            {
                Type = CredTypeGeneric,
                TargetName = TargetName(login),
                UserName = login.Trim(),
                CredentialBlob = blobPtr,
                CredentialBlobSize = (uint)blob.Length,
                Persist = CredPersistLocalMachine,
            };

            if (!CredWrite(ref credential, 0))
            {
                throw new Win32Exception(Marshal.GetLastWin32Error());
            }
        }
        finally
        {
            // Затираем копию токена в неуправляемой памяти и освобождаем её.
            Marshal.Copy(new byte[blob.Length], 0, blobPtr, blob.Length);
            Marshal.FreeHGlobal(blobPtr);
            Array.Clear(blob);
        }

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task<string?> GetTokenAsync(string login, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(login);

        if (!CredRead(TargetName(login), CredTypeGeneric, 0, out IntPtr credentialPtr))
        {
            int error = Marshal.GetLastWin32Error();
            if (error == ErrorNotFound)
            {
                return Task.FromResult<string?>(null);
            }

            throw new Win32Exception(error);
        }

        try
        {
            CREDENTIAL credential = Marshal.PtrToStructure<CREDENTIAL>(credentialPtr);
            if (credential.CredentialBlob == IntPtr.Zero || credential.CredentialBlobSize == 0)
            {
                return Task.FromResult<string?>(null);
            }

            string token = Marshal.PtrToStringUni(credential.CredentialBlob, (int)credential.CredentialBlobSize / 2);
            return Task.FromResult<string?>(token);
        }
        finally
        {
            // Память под запись выделила Windows, поэтому и освобождает её функция Windows.
            CredFree(credentialPtr);
        }
    }

    /// <inheritdoc />
    public Task DeleteTokenAsync(string login, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(login);

        if (!CredDelete(TargetName(login), CredTypeGeneric, 0))
        {
            int error = Marshal.GetLastWin32Error();
            if (error != ErrorNotFound)
            {
                throw new Win32Exception(error);
            }
        }

        return Task.CompletedTask;
    }

    /// <summary>
    /// Структура <c>CREDENTIALW</c> из <c>wincred.h</c>. Поля идут строго в том же порядке и тех же
    /// размеров, что и в C: <see cref="LayoutKind.Sequential"/> так и раскладывает их в памяти.
    /// <see cref="CharSet.Unicode"/> — строки передаются как UTF-16 (W-версии функций).
    /// </summary>
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct CREDENTIAL
    {
        public uint Flags;
        public uint Type;
        public string? TargetName;
        public string? Comment;
        public FILETIME LastWritten;
        public uint CredentialBlobSize;
        public IntPtr CredentialBlob;
        public uint Persist;
        public uint AttributeCount;
        public IntPtr Attributes;
        public string? TargetAlias;
        public string? UserName;
    }

    // SetLastError = true: после ошибки код можно получить через Marshal.GetLastWin32Error().
    [DllImport("advapi32.dll", EntryPoint = "CredWriteW", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool CredWrite(ref CREDENTIAL credential, uint flags);

    [DllImport("advapi32.dll", EntryPoint = "CredReadW", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool CredRead(string target, uint type, uint flags, out IntPtr credential);

    [DllImport("advapi32.dll", EntryPoint = "CredDeleteW", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool CredDelete(string target, uint type, uint flags);

    [DllImport("advapi32.dll")]
    private static extern void CredFree(IntPtr buffer);
}
