# ES.OrderPayments.API

Mikroserwis do obsługi webhooków płatności. Odbiera potwierdzenia płatności od providerów, 
waliduje dane i sygnaturę HMAC, aktualizuje status zamówienia i zapisuje zdarzenie do Outboxa.

## Stack

- .NET 10 / ASP.NET Core
- EF Core (SQLite)
- FluentValidation

## Architektura

Walidacja podzielona na dwie warstwy:
- Strukturalna — FluentValidation sprawdza poprawność pól w requeście
- Biznesowa — `WebhookProcessingService weryfikuje sygnaturę, powtarzalność evenów, zgodność kwot i statusy zamówień

Błędy biznesowe rzucane jako dedykowane wyjątki (InvalidSignatureException, OrderNotFoundException itp.), 
przechwytywane przez globalny midelwarre ExceptionHandlingMiddleware mapowane do Problem Details.

## Uruchomienie 

Aplikacja startuje na `http://localhost:5027`.

## Testowanie

Plik `ES.OrderPayments.API.http` zawiera scenariusze testowe .
