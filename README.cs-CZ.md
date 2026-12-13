# NØVA OS

### Your setup. Your experience.

### Vaše sestava. Vaše zkušenost.

**Personalizované prostředí Windows postavené na výkonu, jednoduchosti a
kontrole.**

NØVA OS je projekt zaměřený na úpravu konfigurace a přípravu instalace
Windows. Jeho cílem je usnadnit vytvoření čistého a promyšleně
nastaveného prostředí Windows s využitím originálních instalačních médií
Microsoftu.

Projekt vzniká jako ekosystém nástrojů, jehož základem je desktopová
aplikace. Do jednoho uceleného prostředí má postupně propojit správu
instalačních médií, systémové profily, konfiguraci a proces přípravy
instalace.

> **Stav projektu:** Raná fáze vývoje. Některé níže popsané funkce jsou
> zatím pouze plánované a nejsou dostupné.

## Vize projektu

Windows se má přizpůsobit uživateli --- ne uživatel Windows.

NØVA OS se zaměřuje na:

-   **Výkon** --- omezení zbytečné aktivity na pozadí a nepotřebných
    komponent tam, kde je to vhodné.
-   **Jednoduchost** --- zpřístupnění konfigurace systému
    prostřednictvím moderního grafického rozhraní.
-   **Soukromí** --- transparentní možnosti nastavení s ohledem na
    ochranu soukromí.
-   **Stabilitu** --- zachování důležitých funkcí Windows, zabezpečení a
    kompatibility.
-   **Personalizaci** --- možnost zvolit si, jak má být systém
    nakonfigurován.
-   **Transparentnost** --- srozumitelné změny, které bude možné podle
    možností také vrátit.

NØVA OS není náhradní operační systém ani upravená distribuce Windows.
Je navržena pro práci s originálními instalačními médii Windows a pro
přizpůsobení instalačního prostředí podle voleb uživatele.

## Ekosystém NØVA

### NØVA Builder

Hlavní desktopová aplikace a základ celého projektu.

Plánované funkce:

-   Import existujícího ISO Windows.
-   Stažení originálních instalačních médií prostřednictvím oficiálních
    distribučních kanálů Microsoftu, pokud to bude podporováno.
-   Kontrola instalačních obrazů, edic a architektur.
-   Nastavení systémového profilu.
-   Příprava upraveného instalačního média.
-   Ověření vstupních dat a výsledného sestavení.

### NØVA Installer

Průvodce instalací nakonfigurovaného prostředí Windows.

Plánované funkce:

-   Jednotný instalační proces s vizuální identitou NØVA.
-   Automatické použití konfigurace.
-   Přehledný stav instalace a zpracování chyb.
-   Kroky podporující obnovu při problémech.

### NØVA Welcome

Úvodní prostředí po dokončení instalace Windows.

Plánované funkce:

-   Volitelná instalace aplikací.
-   Doporučení ovladačů podle hardwaru.
-   Úvodní konfigurace systému.
-   Uživatelské preference a personalizace.

### NØVA Control Center

Centrální aplikace pro správu nainstalovaného systému.

Plánované funkce:

-   Správa aplikací a sledování aktualizací.
-   Nastavení herního výkonu a systému.
-   Nastavení soukromí.
-   Správa vzhledu a motivů.
-   Diagnostika systému.
-   Obnovení výchozího nastavení a konfigurace.

*Tyto komponenty představují dlouhodobý směr projektu. Nejsou všechny
implementované ani aktuálně dostupné.*

## Systémové profily

NØVA OS je navržena se třemi profily:

### Gaming

Pro počítače využívané především k hraní her.

-   Omezení zbytečné aktivity na pozadí.
-   Bezpečné odstranění nepotřebných předinstalovaných aplikací.
-   Nastavení zaměřené na hraní.
-   Zachování důležitých funkcí Windows, her a ovladačů.

### Gaming & Streaming

Pro uživatele, kteří hrají hry a současně tvoří nebo vysílají obsah.

-   Konfigurace zaměřená na hraní.
-   Zachování kompatibility s OBS a streamovacími aplikacemi.
-   Zachování potřebných funkcí zvuku, záznamu a zachytávání obrazu.
-   Vyvážení zátěže na pozadí s ohledem na streamování.

### Běžné používání

Pro každodenní práci s počítačem.

-   Čisté prostředí Windows.
-   Méně nepotřebných předinstalovaných aplikací.
-   Nastavení s ohledem na soukromí.
-   Široká kompatibilita s aplikacemi a hardwarem.

Profily mají zůstat transparentní a konfigurovatelné. Samotný výběr
profilu nesmí být prezentován jako již provedená optimalizace, pokud
příslušné operace skutečně neproběhly.

## Vizuální identita

NØVA OS se drží prémiového futuristického směru:

-   Grafitový základ a kosmicky fialové odstíny.
-   Decentní fialové akcenty a kovově stříbrné detaily.
-   Vrstvené plochy, jemné světelné efekty a kontrolované gradienty.
-   Přehledná hierarchie informací a jednotné ovládání.
-   Typografie Exo 2.

Cílem je osobitý a propracovaný produkt, nikoli přeplácané herní
rozhraní.

## Technologie

  Technologie                                Využití
  ------------------------------------------ -----------------------------------------
  C#                                         Vývoj aplikace
  .NET 10                                    Aplikační framework
  WinUI 3                                    Desktopové uživatelské rozhraní
  Windows App SDK                            Platforma aplikací Windows
  CommunityToolkit.Mvvm                      Implementace MVVM
  Microsoft.Extensions.DependencyInjection   Dependency injection
  System.Text.Json                           Ukládání konfigurace
  Windows ADK                                Plánované operace s instalací a médii
  PowerShell                                 Plánované provisionování a automatizace
  Git                                        Správa verzí

Architektura aplikace odděluje uživatelské rozhraní, modely, služby a
ViewModely.

## Aktuální stav vývoje

**Fáze: Raný vývoj / základ Alpha**

Současnou prioritou je vytvoření spolehlivého základu Builderu před
implementací kompletního procesu přípravy instalačních médií.

  Oblast                                Stav
  ------------------------------------- --------------------------
  Základ desktopové aplikace WinUI 3    Ve vývoji
  Navigace a struktura aplikace         Implementováno
  Základ vizuální identity              Implementováno
  Základ lokalizace                     Implementováno
  Model konfigurace                     Implementováno
  Ukládání konfigurace do JSON          Počáteční implementace
  Tři systémové profily                 Počáteční propojení s UI
  Dashboard                             Ve vývoji
  Kontrola instalačních médií Windows   Plánováno
  Automatické stažení ISO Windows       Plánováno
  Engine pro přípravu ISO               Plánováno
  Automatické provisionování            Plánováno
  NØVA Installer                        Plánováno
  NØVA Welcome                          Ve vývoji (základ)
  NØVA Control Center                   Ve vývoji (základ)

Uvedený stav popisuje průběh vývoje. Plánované funkce nejsou
prezentovány jako již funkční.

## Originální instalační média Windows a licence

NØVA OS je navržena pro práci s originálními a neupravenými instalačními
médii Windows získanými od Microsoftu nebo z jiného výslovně
autorizovaného distribučního kanálu.

Zásady projektu:

-   Nepoužívat upravené instalační obrazy Windows od třetích stran.
-   Nedistribuovat proprietární instalační obrazy Windows společnosti
    Microsoft.
-   Neposkytovat produktové klíče ani neobcházet aktivaci Windows.
-   Uživatel odpovídá za vlastnictví odpovídající licence Windows.
-   Zachovat důležité bezpečnostní funkce a systémové komponenty
    Windows.
-   Před použitím ověřovat stažená nebo importovaná instalační média.

NØVA OS přizpůsobuje instalační prostředí, ale neposkytuje licenci k
systému Windows.

## Struktura repozitáře

Struktura se může s růstem projektu měnit. Současné uspořádání odděluje
aplikaci Builder, dokumentaci, konfiguraci a generované architektonické
informace.

``` text
NOVA-OS/
├── NovaOS.Builder/            (WinUI app + Documentation/Vision/)
├── NovaOS.ControlCenter/      (WinUI app + Documentation/Vision/)
├── NovaOS.Welcome/            (WinUI app + Documentation/Vision/)
├── NovaOS.Shared.Contracts/   (shared .NET contracts)
├── Documentation/             (centralized docs index)
│   ├── Builder/
│   ├── ControlCenter/
│   ├── Welcome/
│   ├── SharedContracts/
│   └── History/
├── graphify-out/              (generated artifacts)
├── NovaOS.slnx
├── README.md
├── README.cs-CZ.md
└── .gitignore
```

Viz centrální index dokumentace: [Documentation/README.md](Documentation/README.md).

## Plán vývoje

  Milník       Zaměření
  ------------ --------------------------------------------------
  0.1 Alpha    Základ aplikace a vizuální identita
  0.2          Kontrola instalačních médií Windows a ISO engine
  0.3          Systémové profily, soukromí a optimalizace
  0.4          Branding NØVA a instalační prostředí
  0.5          Úvodní prostředí Welcome a katalog aplikací
  0.6          Control Center a správa aktualizací
  0.9 Beta     Integrace, testování a stabilizace
  1.0 Stable   První stabilní verze ekosystému

Milníky představují vývojové cíle, nikoli garantované termíny vydání.
Jejich rozsah a pořadí se mohou podle výsledků vývoje změnit.

## Zásady projektu

1.  Používat originální instalační zdroje Windows.
2.  Nikdy neobcházet licencování ani aktivaci Windows.
3.  Zachovávat důležité bezpečnostní a systémové funkce.
4.  Nevymýšlet výkonnostní výsledky ani počty provedených optimalizací.
5.  Neskrývat ani nezkreslovat změny systému.
6.  Ponechat instalaci volitelných aplikací pod kontrolou uživatele.
7.  Zajistit srozumitelnost konfigurace a možnost obnovy.

## Licence

NØVA OS je proprietární projekt. Veškerá práva náleží držiteli
autorských práv.

Bez předchozího písemného souhlasu není povoleno projekt kopírovat,
upravovat, dále distribuovat ani komerčně využívat, s výjimkou případů,
kdy jinak stanoví příslušné právní předpisy nebo licence komponent
třetích stran.

Knihovny, fonty a další externí prostředky se nadále řídí vlastními
licencemi. Podrobnosti jsou uvedeny v souborech `LICENSE` a
`THIRD_PARTY_NOTICES.md`.

------------------------------------------------------------------------

## NØVA OS

**Your setup. Your experience.**

*Lepší prostředí Windows začíná na kvalitních základech.*
