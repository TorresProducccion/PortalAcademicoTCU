# Análisis de reutilización del template Bootstrap 5
## Portal Académico "El Niño y la Bola" — ASP.NET Core MVC .NET 10

> Documento de arquitectura / análisis funcional. **No contiene código, modelos, base de datos, controladores ni migraciones.** Su objetivo es definir cómo se reutiliza el prototipo `prototipo-el-nino-y-la-bola-bootstrap.html` en el proyecto MVC.
>
> **Stack objetivo:** ASP.NET Core MVC .NET 10 · Bootstrap 5 · SQL Server · ASP.NET Identity + JWT · Gmail API (correos).
> **Estado del proyecto al analizar:** scaffold MVC mínimo (.NET 10), **sin Identity ni EF Core todavía**.

---

## 0. Decisiones de alcance confirmadas

| Tema | Decisión |
|---|---|
| **Multi-tenant (Compañías)** | ✅ **Sí.** "Compañía" es una entidad. Puede haber **varios coordinadores por compañía**, y cada coordinador administra **solo** las compañías a las que está asignado. El **Administrador es global**. |
| **Alta de cuentas** | El **Administrador crea las cuentas**. El sistema **envía un correo** (Gmail API) al usuario solicitante con su **nombre de usuario** y un **link** para activar la cuenta y **establecer su contraseña**. |
| **Expiración del link** | El correo/enlace de activación **expira a los 15 días**. |
| **Política de contraseñas** | Al cambiar la contraseña, **no puede ser igual a las últimas 3**. |
| **Seguridad** | **ASP.NET Identity** (usuarios y roles) + **JWT** (tokens; p. ej. enlace de activación y/o API). |
| **Correos** | **Gmail API**. |

> Estas decisiones **invalidan** la hipótesis inicial de "blog mono-tenant" y **añaden vistas y flujos que el prototipo no contempla** (ver §9, GAPS).

---

## 1. Resumen ejecutivo

El archivo es un **prototipo SPA de demostración** (una sola página HTML que simula navegación con JavaScript: `data-nav`, `data-panel`, clases `.vista.activa`). Visualmente está muy completo; su **mecánica es incompatible con MVC** y se descarta. Se hereda **el lenguaje visual** (CSS, tipografía, paleta, componentes y marcado), no la mecánica.

**Regla de oro:** del prototipo se hereda el **diseño**, nunca la **navegación**. Cada `<section class="vista">` se convierte en una **View de Razor servida por una acción de controlador con ruta real**.

| Aspecto | Veredicto |
|---|---|
| Sistema de diseño (CSS, tipografía, paleta, componentes) | ✅ Reutilizar ~100% |
| Marcado de cada vista/sección | ✅ Reutilizar como base de Views/Partials |
| Motor SPA (JS `ir()`, `data-nav`, `data-panel`, `.vista/.activa`) | ❌ Eliminar — lo reemplaza el enrutamiento MVC |
| Selector de roles "demo" | ❌ Eliminar — riesgo de seguridad crítico |
| Login casero | 🔁 Reemplazar por Identity + flujo de activación por correo |

---

## 2. Análisis de la estructura visual

### 2.1 Sistema de diseño (el activo más valioso)
- **Tipografía:** `Outfit` (títulos/marca) + `Inter` (cuerpo) — Google Fonts.
- **Framework:** Bootstrap 5.3.3 + Bootstrap Icons 1.11.3 (por **CDN**).
- **Paleta por variables CSS** (`:root`): azul `#2C74B3`, verde `#5BA82E`, tintas y líneas. **Sobrescribe `--bs-primary`** → tema coherente sin recompilar SASS.
- **Logo SVG inline** (`<symbol id="logo">`): "muñequito abrazando el planeta". Reutilizable en navbar, sidebar, footer y hero.
- **Clases utilitarias propias:** `badge-cat`, `card-hover`, `img-card` + gradientes (`g-azul/verde/indigo/teal/amber`), `cat-ico`, `eyebrow`, `stat-num`, `metric`, `avatar`, `page-head`, `hero`, `mega`.

### 2.2 Las 9 "vistas" del prototipo
| # | `id` de la sección | Rol/área | Propósito |
|---|---|---|---|
| 1 | `view-home` | Público | Landing: hero, destacadas, categorías, recientes, populares, recursos, CTA |
| 2 | `view-explorar` | Público | Listado con filtros laterales, orden y paginación |
| 3 | `view-detalle` | Público | Detalle de publicación + recursos + comentarios + relacionadas |
| 4 | `view-recursos` | Público | Galería de PDFs descargables con filtros por categoría |
| 5 | `view-login` | Público | Login + registro + **selector demo de roles (a eliminar)** |
| 6 | `view-dash-admin` | Administrador | Resumen, Usuarios, Compañías, Publicaciones, Categorías, Niveles, Recursos, Comentarios, Auditoría |
| 7 | `view-dash-coordinador` | Coordinador | Resumen, Aprobaciones, Publicaciones, Comentarios, Contenido |
| 8 | `view-dash-tutor` | Tutor | Mis publicaciones, Nueva publicación, Recursos, Comentarios |
| 9 | `view-dash-lector` | Lector | Mi cuenta, Mis comentarios, Mis descargas |

### 2.3 Dominio inferido (solo contexto; no se construye en esta fase)
- **Roles Identity:** `Administrador` (global), `Coordinador`, `Tutor`, `Lector`.
- **Entidades implícitas:** Compañía, Usuario, Publicación, Categoría, Nivel académico, Recurso (PDF), Comentario, Auditoría, (Historial de contraseñas, Invitación/Token de activación).
- **Relación clave:** Coordinador ↔ Compañía es **muchos a muchos** (varios coordinadores por compañía; un coordinador puede tener compañías asignadas).
- **Flujo editorial:** Tutor crea → *Borrador* → *Pendiente* (envía a aprobación) → Coordinador/Admin → *Publicado* / *Rechazado* / *Archivado*.
- **Flujo de alta de cuenta:** Solicitud/registro de datos → Admin crea la cuenta → correo (Gmail API) con usuario + link → usuario activa y define contraseña (link válido 15 días).

---

## 3. Inventario de reutilización

### 3.1 ✅ Layouts reutilizables
El prototipo contiene **dos cáscaras de layout** (el JS oculta navbar/footer al entrar a un dashboard):

| Layout propuesto | Compuesto por | Lo usan |
|---|---|---|
| **`_LayoutPublico`** | Navbar + mega-menú + `@RenderBody` + Footer | Home, Explorar, Detalle, Recursos, Login/Activación |
| **`_LayoutPanel`** (dashboard) | Sidebar (`dash-side`) + Topbar (`dash-top`) + `dash-body` con `@RenderBody` | Admin, Coordinador, Tutor, Lector |

### 3.2 ✅ Componentes reutilizables (→ Partials / ViewComponents)
| Componente del prototipo | Dónde aparece | Reutilización MVC |
|---|---|---|
| Card de publicación (`img-card` + `badge-cat` + título + meta) | Home, Explorar, Detalle | `_PublicacionCard` (Partial) |
| Card de recurso (icono PDF + descargar / candado) | Home, Recursos, Detalle | `_RecursoCard` (Partial) |
| Card de categoría (`cat-ico` + contador) | Home | `_CategoriaCard` (Partial) |
| Tarjeta métrica/KPI (`metric` + `stat-num`) | 4 dashboards | `_Metric` (Partial parametrizada) |
| Badge de categoría (`badge-cat` / `.verde`) | Todo el portal | TagHelper o Partial |
| Badge de estado (Publicado/Pendiente/Borrador/Archivado/Rechazado) | Tablas | `_EstadoBadge` mapeada a `enum` |
| Avatar de iniciales | Comentarios, topbars, tablas | `_Avatar` |
| Breadcrumb | Explorar, Detalle | Partial / ViewComponent |
| Paginación | Explorar | Partial (idealmente `X.PagedList`) |
| Item de comentario | Detalle, dashboards | `_Comentario` |
| Lista "Populares" (ranking) | Home | ViewComponent |
| Banner CTA | Home | Partial estático |
| Hero con buscador + contadores | Home | Partial |

### 3.3 ✅ Páginas reutilizables (→ Views)
| Vista prototipo | Controlador/acción sugerida | Reutilización |
|---|---|---|
| `view-home` | `Home/Index` | Alta — conectar a datos reales |
| `view-explorar` | `Publicaciones/Index` (filtros + paginación) | Alta |
| `view-detalle` | `Publicaciones/Detalle/{slug}` | Alta |
| `view-recursos` | `Recursos/Index` | Alta |
| `view-login` | **Identity** (`Login` + flujo de activación) | Media — se rehace |

### 3.4 ✅ Menús reutilizables
| Menú | Reutilización | Nota |
|---|---|---|
| Navbar público + buscador + botón login | ✅ Alta | Mostrar "Iniciar sesión" o avatar según `User.Identity.IsAuthenticated` |
| Mega-menú "Explorar" | 🔁 Modificar | Hoy **hardcodeado**; volverlo data-driven desde la tabla *Niveles* |
| Sidebars de dashboard (4, uno por rol) | ✅ Alta | Menú controlado por rol Identity / `[Authorize(Roles)]` |
| Footer (Niveles/Explorar/Cuenta) | ✅ Alta | Enlaces a rutas reales |

### 3.5 ✅ Dashboards reutilizables
Los **4 dashboards comparten la misma cáscara** (`dash` + `dash-side` + `dash-top` + `dash-body`). Un solo **`_LayoutPanel`**; cada rol aporta su menú + sus vistas de panel. El patrón "genérico" (`panel-*-generic` con título dinámico) anticipa **CRUDs repetibles** → acciones `Index/Create/Edit/Delete` con un patrón de vista común. El menú del Coordinador debe filtrarse por **sus compañías asignadas**.

### 3.6 ✅ Tablas reutilizables
Mismo patrón `table align-middle` + `thead` tenue en mayúsculas + badges de estado + botones de acción:
Publicaciones recientes (Admin), Usuarios, Publicaciones, Auditoría, Aprobaciones (Coordinador), Mis publicaciones (Tutor).
→ **Patrón de tabla de gestión reutilizable** (`_TablaGestion` o convención de ViewComponent), con paginación/orden server-side.

### 3.7 ✅ Formularios reutilizables
| Formulario | Reutilización | Adaptación clave |
|---|---|---|
| Buscador (hero + navbar + explorar) | ✅ | `GET` con querystring |
| Filtros laterales (checkboxes + orden) | ✅ | Enlazar a ViewModel de filtros |
| Login | 🔁 | Identity + antiforgery + validación |
| Nueva/Editar publicación (título, resumen, nivel, categoría, contenido, PDF) | ✅ Alta | Editor enriquecido + validación + subida controlada |
| Editar perfil | ✅ | Identity / ViewModel |

### 3.8 🔁 Componentes que deben MODIFICARSE
1. **Mega-menú** → data-driven desde *Niveles*; **corregir error de datos**: la columna "Primaria" lista "Bachillerato" (no corresponde).
2. **Login** → reemplazar por **ASP.NET Identity** (validación, antiforgery, restablecer contraseña real).
3. **Formulario público "Crear cuenta"** → **NO** crea cuentas directamente. Se convierte en **"Solicitar cuenta"** (el Admin la aprueba/crea y dispara el correo), o se elimina del público según se decida. El alta efectiva la hace el Administrador.
4. **`img-card` con gradiente + icono** → usarlo como *fallback*: `<img>` real si la publicación tiene portada; gradiente si no.
5. **Botones de descarga / candado "Acceso autorizado"** → resolver con `[Authorize]` real, no con `data-nav="login"`.
6. **`input type="file"` (PDF)** → validación server-side (tipo MIME, tamaño), estrategia de almacenamiento y descarga protegida.
7. **Estilos inline** → migrar a `wwwroot/css/site.css`.
8. **Tokens placeholder** (`GLOBAL_ADMIN`, `NOHAVE`) → valores reales de *seed*.

### 3.9 ❌ Componentes que deben ELIMINARSE
1. **Todo el motor SPA JavaScript** (`ir()`, `data-nav`, `data-panel`, `.vista/.activa`, `<script>` final) → lo sustituye el enrutamiento MVC.
2. **Tarjeta "Vista de demostración — entra a cada panel"** con los 4 botones de rol → **riesgo de seguridad crítico**: entra a cualquier panel sin autenticación. Eliminar.
3. **Truco JS de ocultar navbar/footer** en dashboards → se resuelve con dos Layouts.
4. **Contadores `data-count` hardcodeados** → conservar el efecto solo si se alimenta con datos reales (opcional).

---

## 4. Mapa de reutilización del template

```
PROTOTIPO (1 archivo HTML SPA)            →   ASP.NET Core MVC .NET 10
─────────────────────────────────────────────────────────────────────────────
<style> :root + clases propias            →   wwwroot/css/site.css
<symbol id="logo"> SVG                     →   Views/Shared/_Logo.cshtml (partial)
CDN Bootstrap/Icons/Fonts                  →   wwwroot/lib (LibMan) o CDN con fallback

NAVBAR + mega-menú + footer                →   _LayoutPublico.cshtml
  └ mega-menú                              →   ViewComponent "MenuNiveles" (data-driven)

CÁSCARA dash-side/dash-top/dash-body       →   _LayoutPanel.cshtml
  └ sidebar por rol                        →   ViewComponent "MenuPanel" (según rol/compañía)

view-home                                  →   Home/Index.cshtml (+ partials de cards)
view-explorar                              →   Publicaciones/Index.cshtml (filtros+paginado)
view-detalle                               →   Publicaciones/Detalle.cshtml
view-recursos                              →   Recursos/Index.cshtml
view-login                                 →   Identity: Login + Activar cuenta + Restablecer
view-dash-admin                            →   Areas/Admin/* (9 vistas)
view-dash-coordinador                      →   Areas/Coordinador/* (filtrado por compañía)
view-dash-tutor                            →   Areas/Tutor/* (incl. Crear/Editar publicación)
view-dash-lector                           →   Areas/Lector/* (Mi cuenta)

Componentes repetidos                      →   Partials / ViewComponents:
  card publicación, card recurso,              _PublicacionCard, _RecursoCard,
  card categoría, métrica, badge estado,       _CategoriaCard, _Metric, _EstadoBadge,
  avatar, breadcrumb, paginación, comentario   _Avatar, _Breadcrumb, _Paginacion, _Comentario

JS SPA (ir, data-nav, data-panel)          →   ❌ ELIMINADO (lo reemplaza routing MVC)
Selector demo de roles                     →   ❌ ELIMINADO (seguridad)
```

---

## 5. Flujo de seguridad y alta de cuentas (nuevo — el prototipo no lo cubre)

Esto **no existe en el prototipo** y es un requisito confirmado; impacta vistas y arquitectura:

1. **Solicitud / creación**: el Administrador crea la cuenta (rol, compañía asignada, datos del usuario).
2. **Correo (Gmail API)**: el sistema envía al correo del solicitante su **nombre de usuario** + un **link de activación** con **token** (candidato a **JWT** firmado, de un solo uso).
3. **Activación**: el usuario abre el link → **vista "Establecer contraseña"** (no existe en el prototipo) → define su contraseña → cuenta activada.
4. **Expiración**: el token/enlace **caduca a los 15 días**; vencido, debe reenviarse desde el panel del Admin.
5. **Política de contraseñas**: además de las reglas estándar de Identity, **no se permite reutilizar las últimas 3** (requiere historial de contraseñas y un validador personalizado).
6. **Roles y autorización**: Identity para usuarios/roles; **JWT** para tokens (activación y/o API). Coordinador acotado a **sus compañías** mediante política de autorización por compañía.

---

## 6. Recomendaciones de adaptación

1. **Dos Layouts, no uno** (`_LayoutPublico` y `_LayoutPanel`) — decisión estructural principal, ya insinuada por el prototipo.
2. **Áreas MVC por rol** (`Areas/Admin`, `Areas/Coordinador`, `Areas/Tutor`, `Areas/Lector`) con `[Authorize(Roles="…")]`. El portal público queda fuera de áreas.
3. **Autorización por compañía** para el Coordinador (policy/requirement que valide la compañía asignada en cada acción).
4. **CSS a archivo externo**; preferible **dependencias locales con LibMan** (Bootstrap, Icons, fuentes) para no depender del CDN.
5. **Mega-menú y filtros = ViewComponents** alimentados por *Niveles* y *Categorías*. Nunca hardcodear taxonomías.
6. **Identity primero**: instalar Identity + JWT + roles sembrados + flujo de activación por correo **antes** de migrar las vistas de panel.
7. **Estados como `enum`** + un único `_EstadoBadge`.
8. **Subida de PDF gobernada**: validación de tipo/tamaño, almacenamiento (`wwwroot/uploads` o blob), descarga protegida por `[Authorize]`.
9. **Servicio de correo (Gmail API)** desacoplado tras una interfaz (`IEmailSender`/servicio propio) + plantilla de correo de activación.
10. **Accesibilidad/SEO** que el prototipo no cubre: `alt`, jerarquía de encabezados, `lang`, `<title>` por vista, slugs en URLs.
11. **Antiforgery + validación** en todos los formularios (TagHelpers `asp-for`, `_ValidationScriptsPartial`).

---

## 7. Ventajas de reutilizar este template

- **Diseño terminado y coherente** (paleta, tipografía, espaciados, componentes) → gran ahorro de UI.
- **Bootstrap 5 puro** (sin frameworks JS pesados) → encaja nativamente con Razor + TagHelpers.
- **Tematización limpia por variables CSS**, sin recompilar SASS.
- **Cobertura funcional amplia ya prototipada** → sirve de **especificación visual viva**.
- **Patrones repetibles ya identificados** (cards, tablas, métricas) → pocos Partials/ViewComponents.
- **Responsive ya contemplado** (breakpoints, grid, sidebar colapsable).

---

## 8. Riesgos

| Riesgo | Severidad | Mitigación |
|---|---|---|
| Selector demo de roles deja paneles abiertos sin auth | 🔴 Crítico | Eliminar; Identity + `[Authorize(Roles)]` |
| Arrastrar la mentalidad SPA (todo en una vista) | 🔴 Alto | Una View por acción; prohibir `data-nav` |
| Autorización por compañía mal aplicada (coordinador ve compañías ajenas) | 🔴 Alto | Policy de compañía probada con tests |
| Token de activación inseguro / sin expiración | 🟠 Medio | JWT firmado, de un solo uso, expira a 15 días |
| Taxonomías hardcodeadas (mega-menú, filtros, niveles) | 🟠 Medio | ViewComponents data-driven |
| Dependencia total del CDN (sin fallback) | 🟠 Medio | LibMan / copia local + SRI |
| Subida de PDF sin validar | 🟠 Medio | Validación server-side + límites |
| Estilos inline dispersos | 🟡 Bajo | Centralizar en `site.css` |
| Falta de accesibilidad/SEO en el marcado base | 🟡 Bajo | alt, encabezados, slugs, metadatos |
| Historial de contraseñas mal implementado | 🟠 Medio | Validador personalizado + tabla de hashes |

---

## 9. GAPS — vistas/flujos que el prototipo NO tiene y hay que diseñar

1. **Establecer contraseña / Activar cuenta** (desde el link del correo, con expiración 15 días). **Inexistente en el prototipo.**
2. **Restablecer contraseña** real (hoy "¿Olvidaste tu contraseña?" es un enlace muerto).
3. **Solicitar cuenta** (si se mantiene un punto de entrada público para pedir alta).
4. **Asignación Coordinador ↔ Compañía** (varios coordinadores por compañía) — gestión en el panel del Admin.
5. **Plantilla de correo de activación** (Gmail API).
6. **Aviso de expiración / reenvío de invitación** desde el panel del Admin.

---

## 10. Propuesta de estructura visual final

```
Views/
├── Shared/
│   ├── _LayoutPublico.cshtml        ← navbar + mega-menú + footer
│   ├── _LayoutPanel.cshtml          ← sidebar + topbar + body
│   ├── _Logo.cshtml                 ← SVG del logo
│   ├── _Navbar.cshtml  _Footer.cshtml
│   ├── Components/  (ViewComponents)
│   │   ├── MenuNiveles  (mega-menú)
│   │   ├── MenuPanel    (sidebar por rol/compañía)
│   │   ├── Populares
│   │   └── Breadcrumb
│   └── Partials/
│       ├── _PublicacionCard  _RecursoCard  _CategoriaCard
│       ├── _Metric  _EstadoBadge  _Avatar  _Comentario
│       └── _Paginacion  _TablaGestion
│
├── Home/        Index            (hero, destacadas, categorías, recientes, CTA)
├── Publicaciones/ Index, Detalle (explorar + detalle)
├── Recursos/    Index
│
Areas/
├── Identity/    Login, EstablecerContrasena, RestablecerContrasena …  (scaffolded + custom)
├── Admin/       Resumen, Usuarios, Companias, Publicaciones,
│                Categorias, Niveles, Recursos, Comentarios, Auditoria
├── Coordinador/ Resumen, Aprobaciones, Publicaciones, Comentarios, Contenido  (acotado a compañía)
├── Tutor/       MisPublicaciones, Crear/Editar, Recursos, Comentarios
└── Lector/      MiCuenta, MisComentarios, MisDescargas

wwwroot/
├── css/site.css        ← variables :root + clases propias del prototipo
├── lib/                ← Bootstrap, Icons, fuentes (LibMan)
└── uploads/            ← PDFs de recursos
```

**Flujo de navegación final (reemplaza al SPA):** `_LayoutPublico` para todo lo público; al iniciar sesión, redirección por rol al Área correspondiente bajo `_LayoutPanel`. "Salir al portal" = enlace normal a `Home/Index`.

---

## 11. Elementos a revisar / reducir para un portal académico

1. **Mega-menú de 5 columnas (~30 enlaces)** (Universidad/Diplomado/Maestría/Licenciatura): muy amplio. Ajustar a los niveles que realmente tendrá contenido y **corregir "Bachillerato" mal ubicado en Primaria**.
2. **Panel "Auditoría"** (Admin): valioso pero candidato a **fase 2** si hay que priorizar.
3. **Contadores animados del hero**: cosméticos; mantener solo si aportan, con datos reales.

> Nota: la dimensión **Compañías** se mantiene (decisión confirmada en §0); **no** se considera innecesaria.

---

*Fin del análisis. Próximo paso sugerido (cuando se autorice a desarrollar): definir el modelo de datos y la configuración de Identity/JWT/Gmail API, partiendo de este mapa de reutilización.*
