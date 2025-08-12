# ASP.NET FormsAuth Cookie Decrypter

Alat za dekripciju **ASP.NET FormsAuthentication** cookieja (naš se zove tipično `.ASPXFORMSAUTH`)

Skripta radi sljedeće:

* učita `machineKey` iz lokalnog `web.config` (mora biti u istom folderu)
* kompajlira `FormsAuthRunner.cs` u temp DLL
* kreira `AppDomain` s konfiguracijom iz `web.config` i pozove `FormsAuthentication.Decrypt(...)`
* vraća sadržaj `FormsAuthenticationTicket` kao JSON

> Napomena 1: na žalost ne ide bolje, treba nam DLL jer se inače `machineKey` ne može koristiti  
  
> Napomena 2: koristi PowerShell 5.1

## Struktura

```
DECRYPT-COOKIE-TOOL/
├─ decrypt-cookie.ps1       # PS skripta (entry point)
├─ FormsAuthRunner.cs       # C# helper (decrypt + JSON dump)
├─ web.config               # Unutra je <machineKey>
└─ README.md
```

Skripta pri prvom pokretanju generira DLL u:

```
%TEMP%\fa-decrypt-{SHA256 hash za FormsAuthRunner.cs}\FormsAuthRunner.dll
```

...a DLL se automatski briše nakon dekripcije.

## Korištenje

1. Zapiši ispravni `machineKey` (validationKey, decryptionKey) u `web.config` i spremi
1. Pokreni skriptu `decrypt-cookie.ps1`
2. Kad skripta zatraži, unesi `.ASPXFORMSAUTH` cookie vrijednost, npr. 

    ```
    3B50 ... {poduži niz hex znamenki} ... C4BD
    ```

3. Skripta prikazuje formatirani JSON output s dekriptiranim vrijednostima

    ```json
    {
    "Name": "ozren",
    "IssueDate": "2025-08-12T10:45:31.0000000Z",
    "Expiration": "2025-08-12T12:45:31.0000000Z",
    "IsPersistent": false,
    "CookiePath": "/",
    "UserData": "role=admin",
    "Version": 2
    }
    ```

## Troubleshooting

* **`Could not load file or assembly 'System.Web'`**  
  Skriptu treba pokrenuti u **PowerShell 5.1**, ne u **PowerShell 7**.

* **`Could not find web.config`**  
  `web.config` mora biti u istom folderu kao `decrypt-cookie.ps1`.
