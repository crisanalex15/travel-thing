# Itinerar

Aplicație web și mobilă pentru **planificarea călătoriilor cu mașina**, **estimarea costului** (carburant, cazare, activități) și **evidența cheltuielilor reale**. Proiect de licență.

> Proiectul a pornit ca **Travel-Thing** (anul 2). Versiunea veche e păstrată temporar în `legacy/` și marcată în git cu tag-ul `travel-thing-v1`.

## Structura repo-ului

```
backend/     API .NET 10, pe straturi: Api / Application / Domain / Infrastructure  (în lucru)
web/         aplicația web: React + TypeScript + Vite                                 (în lucru)
mobile/      aplicația Android: React Native (Expo)                                   (planificat)
docs/        planul proiectului și documente pentru licență
openspec/    specificațiile funcționalităților (OpenSpec)
legacy/      codul vechi Travel-Thing, ca referință până e înlocuit
```

## Pornire

- backend: [backend/README.md](backend/README.md)
- web: [web/README.md](web/README.md)

## Documentație

- [docs/ITINERAR.md](docs/ITINERAR.md): viziune, decizii, arhitectură, logica de planificare, etape
- [docs/propunere-licenta.txt](docs/propunere-licenta.txt): propunerea pentru coordonator

## Rularea versiunii vechi (legacy)

Cheile API **nu** sunt în cod. Se setează local cu `dotnet user-secrets`:

```
cd legacy/backend/TravelThingBackend
dotnet user-secrets set "OpenRouteService:ApiKey" "<cheia ta>"
dotnet user-secrets set "OpenTripMap:ApiKey" "<cheia ta>"
dotnet run
```

```
cd legacy/web
npm install
npm run dev
```
