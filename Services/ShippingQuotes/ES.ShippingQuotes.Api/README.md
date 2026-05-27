# ES.ShippingQuotes.Api

Projekt mikro-usługi wyceny kosztów wysyłki (**ShippingQuotes.Api**) zintegrowany z API zewnętrznego partnera (stubbed). 

Usługa wspiera automatyczny cache-aside, retry, circuit breaker, timeouty, śledzenie korelacji logów (Correlation ID) oraz zbieranie metryk.

## Endpointy API

### 1. Wycena wysyłki
GET `/api/v1/shipping-quotes?country=...&weightGrams=...&service=...`
  - Pobiera wycenę paczki.
  - Zwraca pola: country, weightGrams, service, grossAmount, currency, source

### 2. Zarządzanie Cache
POST `/internal/cache/invalidate?key=...`
  - Czyści wybrany klucz lub całą pamięć podręczną (jeśli parametr `key` nie zostanie podany).

### 3. Metryki usługi
GET /internal/metrics
  - Zwraca metryki: totalRequests, cacheHits, cacheMisses, providerFailures


## Architektura Cache (Uzasadnienie Wyboru)

Jako backend pamięci podręcznej wybrano cache w pamięci procesu (IMemoryCache). 
Ponieważ:
- Dostęp do danych w pamięci RAM procesu jest niezwykle szybki 
- Brak zewnętrznych zależności -co upraszcza środowisko programistyczne, deployment i uruchamianie testów integracyjnych
- w pełni spełnia kryteria aplikacji dodatkowo skala aplikacji nie wymaga nic inego

W przypadku skalowania horyzontalnego (wielu instancji API) i konieczności wdrożenia cache rozproszonego (np. Redis), wystarczy podmienić implementację interfejsu: ICacheService