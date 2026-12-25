# Arquitectura Funcional del Sistema
## Portal Académico "El Niño y la Bola"

> Documento funcional / de análisis. **No contiene código, modelos, base de datos ni migraciones.**
> **Stack objetivo:** ASP.NET Core MVC .NET 10 · Bootstrap 5 · SQL Server · ASP.NET Identity + JWT · Gmail API.
> **Multi-tenant confirmado:** "Compañía" es entidad; varios coordinadores por compañía; coordinador acotado a sus compañías asignadas; Administrador global.
> Complementa a `docs/analisis-reutilizacion-template.md`.

---

## 1. Actores y roles

| Rol | Autenticado | Ámbito | Descripción |
|---|---|---|---|
| **Invitado** | No | Público | Visitante anónimo. Lee contenido publicado, explora y busca. No comenta ni descarga material protegido. |
| **Consultor/Lector** | Sí | Personal | Usuario registrado. Comenta, descarga recursos autorizados, gestiona su perfil y su actividad. Puede no pertenecer a compañía. |
| **Tutor Académico** | Sí | Su compañía | Crea y edita sus publicaciones, sube recursos, envía contenido a aprobación. Acotado a su compañía. |
| **Coordinador Académico** | Sí | Compañías asignadas | Aprueba/rechaza publicaciones, modera y supervisa el contenido **solo de las compañías que tiene asignadas**. Pueden existir varios por compañía. |
| **Administrador** | Sí | Global | Control total: usuarios, compañías, taxonomías, contenido, recursos, comentarios, auditoría y configuración. Crea cuentas y dispara invitaciones. |

**Herencia de capacidades (cada rol incluye lo del anterior en el eje de lectura):**
`Invitado ⊂ Lector ⊂ Tutor ⊂ Coordinador ⊂ Administrador` (en privilegios de lectura/portal). En privilegios de gestión, cada rol tiene su propio dominio acotado.

---

## 2. Mapa de módulos y submódulos

```
M01 · PORTAL PÚBLICO (Sitio académico)
     ├─ Inicio / Landing (hero, destacadas, categorías, recientes, populares, CTA)
     ├─ Exploración de contenido (por nivel / categoría, filtros, orden, paginación)
     ├─ Detalle de publicación (contenido, recursos asociados, comentarios, relacionadas)
     ├─ Recursos públicos (catálogo descargable)
     └─ Búsqueda global

M02 · SEGURIDAD Y ACCESO (Identidad)
     ├─ Autenticación (login / logout, sesión, JWT)
     ├─ Solicitud de cuenta (alta solicitada por el usuario)
     ├─ Activación de cuenta (link de correo, expiración 15 días, establecer contraseña)
     ├─ Gestión de contraseñas (restablecer, cambiar, historial últimas 3)
     └─ Roles y autorización (por rol y por compañía)

M03 · GESTIÓN DE USUARIOS (Admin)
     ├─ CRUD de usuarios
     ├─ Asignación de rol
     ├─ Asignación de usuario ↔ compañía
     ├─ Invitaciones / reenvío de activación
     └─ Estados (activo / inactivo / pendiente de activación)

M04 · GESTIÓN DE COMPAÑÍAS (Admin)
     ├─ CRUD de compañías
     ├─ Asignación de coordinadores (N:N)
     └─ Configuración por compañía

M05 · CONTENIDO ACADÉMICO (Publicaciones)  ← módulo núcleo
     ├─ Creación / edición (Tutor)
     ├─ Flujo editorial y aprobaciones (Coordinador / Admin)
     ├─ Estados (Borrador, Pendiente, Publicado, Rechazado, Archivado)
     ├─ Categorización y nivelación
     ├─ Recursos asociados
     └─ Publicaciones relacionadas

M06 · RECURSOS (Material descargable / PDF)
     ├─ Subida y catalogación
     ├─ Control de acceso (público vs. autorizado)
     └─ Descargas y registro

M07 · TAXONOMÍAS (Configuración académica)
     ├─ Categorías (Matemáticas, Ciencias, Lenguaje, Inglés, TCU, Cursos…)
     └─ Niveles académicos (Primaria, Secundaria, Universidad, Idiomas)

M08 · COMENTARIOS E INTERACCIÓN
     ├─ Comentar (Lector)
     ├─ Moderación (Coordinador / Admin)
     └─ Mi historial de comentarios

M09 · NOTIFICACIONES Y CORREO (Gmail API)
     ├─ Plantillas de correo
     ├─ Envío de invitación / activación
     └─ Avisos (aprobación pendiente, resultado de revisión…)

M10 · AUDITORÍA Y TRAZABILIDAD
     ├─ Registro de acciones
     └─ Consulta y filtrado

M11 · PANELES / DASHBOARDS (por rol)
     ├─ Dashboard Administrador
     ├─ Dashboard Coordinador
     ├─ Dashboard Tutor
     └─ Dashboard Lector (Mi cuenta)

M12 · PERFIL / MI CUENTA
     ├─ Datos personales
     ├─ Cambiar contraseña
     ├─ Mis comentarios
     └─ Mis descargas
```

---

## 3. Catálogo de casos de uso

> Notación: **CU-[Módulo]-[#]**. "Actor" indica el rol mínimo requerido.

### M01 · Portal público
| ID | Caso de uso | Actor |
|---|---|---|
| CU-01-01 | Ver página de inicio (destacadas, categorías, recientes, populares) | Invitado |
| CU-01-02 | Explorar publicaciones por nivel | Invitado |
| CU-01-03 | Explorar publicaciones por categoría | Invitado |
| CU-01-04 | Filtrar y ordenar resultados (recientes/populares/comentadas) | Invitado |
| CU-01-05 | Leer el detalle de una publicación publicada | Invitado |
| CU-01-06 | Buscar contenido (texto libre) | Invitado |
| CU-01-07 | Ver recursos públicos y descargarlos | Invitado |
| CU-01-08 | Ver publicaciones relacionadas | Invitado |

### M02 · Seguridad y acceso
| ID | Caso de uso | Actor |
|---|---|---|
| CU-02-01 | Iniciar sesión | Lector+ |
| CU-02-02 | Cerrar sesión | Lector+ |
| CU-02-03 | Solicitar una cuenta | Invitado |
| CU-02-04 | Activar cuenta desde el correo y establecer contraseña | Invitado (con token) |
| CU-02-05 | Solicitar restablecer contraseña | Lector+ |
| CU-02-06 | Restablecer contraseña (validando historial de últimas 3) | Lector+ |
| CU-02-07 | Cambiar contraseña desde el perfil | Lector+ |
| CU-02-08 | Ser redirigido al panel correcto según rol tras el login | Lector+ |

### M03 · Gestión de usuarios
| ID | Caso de uso | Actor |
|---|---|---|
| CU-03-01 | Crear una cuenta de usuario (define rol y compañía) | Admin |
| CU-03-02 | Disparar envío de invitación / activación por correo | Admin |
| CU-03-03 | Reenviar invitación (si expiró el enlace) | Admin |
| CU-03-04 | Editar datos / rol / compañía de un usuario | Admin |
| CU-03-05 | Activar / desactivar un usuario | Admin |
| CU-03-06 | Listar y buscar usuarios | Admin |

### M04 · Gestión de compañías
| ID | Caso de uso | Actor |
|---|---|---|
| CU-04-01 | Crear / editar / eliminar compañía | Admin |
| CU-04-02 | Asignar uno o varios coordinadores a una compañía | Admin |
| CU-04-03 | Listar compañías y sus coordinadores | Admin |

### M05 · Contenido académico (publicaciones)
| ID | Caso de uso | Actor |
|---|---|---|
| CU-05-01 | Crear publicación en borrador | Tutor |
| CU-05-02 | Editar publicación propia | Tutor |
| CU-05-03 | Asociar nivel y categoría | Tutor |
| CU-05-04 | Adjuntar recursos a la publicación | Tutor |
| CU-05-05 | Enviar publicación a aprobación | Tutor |
| CU-05-06 | Listar publicaciones pendientes de su compañía | Coordinador |
| CU-05-07 | Previsualizar publicación pendiente | Coordinador |
| CU-05-08 | Aprobar publicación | Coordinador / Admin |
| CU-05-09 | Rechazar publicación (con motivo) | Coordinador / Admin |
| CU-05-10 | Archivar / despublicar publicación | Coordinador / Admin |
| CU-05-11 | Gestionar todas las publicaciones (global) | Admin |

### M06 · Recursos
| ID | Caso de uso | Actor |
|---|---|---|
| CU-06-01 | Subir recurso (PDF) con validación de tipo/tamaño | Tutor |
| CU-06-02 | Marcar recurso como público o de acceso autorizado | Tutor / Admin |
| CU-06-03 | Descargar recurso público | Invitado |
| CU-06-04 | Descargar recurso autorizado | Lector+ |
| CU-06-05 | Administrar catálogo de recursos | Admin |

### M07 · Taxonomías
| ID | Caso de uso | Actor |
|---|---|---|
| CU-07-01 | CRUD de categorías | Admin |
| CU-07-02 | CRUD de niveles académicos | Admin |

### M08 · Comentarios
| ID | Caso de uso | Actor |
|---|---|---|
| CU-08-01 | Comentar una publicación | Lector+ |
| CU-08-02 | Ver mis comentarios | Lector+ |
| CU-08-03 | Ocultar / moderar comentario de la compañía | Coordinador |
| CU-08-04 | Moderar cualquier comentario | Admin |

### M09 · Notificaciones y correo
| ID | Caso de uso | Actor |
|---|---|---|
| CU-09-01 | Enviar correo de invitación/activación (Gmail API) | Sistema |
| CU-09-02 | Notificar a coordinador que hay contenido pendiente | Sistema |
| CU-09-03 | Notificar a tutor el resultado de la revisión | Sistema |

### M10 · Auditoría
| ID | Caso de uso | Actor |
|---|---|---|
| CU-10-01 | Registrar automáticamente acciones sensibles | Sistema |
| CU-10-02 | Consultar y filtrar la bitácora | Admin |

### M12 · Perfil / Mi cuenta
| ID | Caso de uso | Actor |
|---|---|---|
| CU-12-01 | Ver y editar datos personales | Lector+ |
| CU-12-02 | Ver mis descargas | Lector+ |
| CU-12-03 | Ver mi actividad/comentarios | Lector+ |

---

## 4. Flujos funcionales principales

### F1 · Alta de cuenta + invitación + activación
1. (Opcional) El **Invitado** envía una **solicitud de cuenta** con sus datos.
2. El **Administrador** crea la cuenta, define **rol** y **compañía**, y marca estado *Pendiente de activación*.
3. El **Sistema** genera un **token de activación (JWT firmado, de un solo uso, expira en 15 días)** y envía un **correo (Gmail API)** con el **nombre de usuario** y el **enlace de activación**.
4. El usuario abre el enlace → **vista "Establecer contraseña"** (valida que el token no haya expirado).
5. Define su contraseña (cumpliendo políticas) → cuenta pasa a *Activa*.
6. Se registra en **Auditoría** la creación y la activación.
> Excepción: token expirado → se invita a solicitar reenvío; el Admin reenvía (CU-03-03).

### F2 · Restablecer / cambiar contraseña (historial últimas 3)
1. Usuario solicita restablecer (enlace por correo) o cambia desde el perfil.
2. Ingresa la nueva contraseña.
3. El **Sistema valida**: políticas de complejidad **+ que no coincida con las últimas 3** usadas (validador de historial).
4. Si es válida, se actualiza y se **archiva el hash anterior** en el historial; si no, se rechaza con mensaje.

### F3 · Flujo editorial de publicación
```
[Tutor] Crear ──► BORRADOR ──► (Enviar a aprobación) ──► PENDIENTE
                                                            │
                         ┌──────────────────────────────────┤
                         ▼                                   ▼
              [Coord/Admin] Aprobar              [Coord/Admin] Rechazar (motivo)
                         │                                   │
                         ▼                                   ▼
                     PUBLICADO ◄─(re-publicar)            RECHAZADO ──► (Tutor edita) ──► BORRADOR
                         │
                         ▼
              [Coord/Admin] Archivar ──► ARCHIVADO
```
- Notificaciones: al pasar a *Pendiente* se avisa al **Coordinador** de la compañía (CU-09-02); al resolver, se avisa al **Tutor** (CU-09-03).
- **Regla multi-tenant:** el Coordinador solo ve/actúa sobre publicaciones de **sus compañías asignadas**.

### F4 · Comentar una publicación
1. **Invitado** ve la invitación "Inicia sesión para comentar".
2. Tras autenticarse, el **Lector** publica su comentario.
3. El comentario queda visible; **Coordinador/Admin** pueden **ocultarlo/moderarlo**.

### F5 · Descargar recurso protegido
1. Usuario solicita descarga de un recurso "Acceso autorizado".
2. El **Sistema verifica autenticación/autorización** (`[Authorize]`).
3. Si procede, entrega el archivo y **registra la descarga**; si no, redirige a login.

### F6 · Exploración pública (Invitado)
Inicio → Explorar (mega-menú por nivel) o Categorías → Listado filtrado/paginado → Detalle → (Recursos públicos / Relacionadas / CTA para registrarse).

### F7 · Login y redirección por rol
Login → según rol: **Admin → Dashboard Admin**, **Coordinador → Dashboard Coordinador**, **Tutor → Dashboard Tutor**, **Lector → Mi cuenta**. (Layout cambia de público a panel.)

### F8 · Autorización por compañía (Coordinador con varias compañías)
1. Coordinador inicia sesión y ve un **selector de compañía** (contexto activo) si tiene más de una.
2. Cada listado/acción se **filtra por la compañía activa** y se valida contra sus compañías asignadas (policy de autorización).

---

## 5. Menús por rol

### 5.1 Menú público (Invitado / no autenticado) — `_LayoutPublico`
- **Navbar:** Inicio · Explorar ▸ (mega-menú: Primaria / Secundaria / Universidad / Idiomas / Otros) · Categorías · Recursos · Acerca · 🔍 Buscar · **Iniciar sesión**.
- **Footer:** Niveles · Explorar · Cuenta.

### 5.2 Lector autenticado
- Navbar público + avatar con: Mi cuenta · Cerrar sesión.
- **Sidebar (Mi cuenta):** Mi cuenta · Mis comentarios · Mis descargas · Ir al portal.

### 5.3 Tutor Académico — `_LayoutPanel`
- **Sidebar:** Mis publicaciones · Nueva publicación · Recursos · Comentarios.
- Topbar: nombre del panel + compañía + Salir al portal.

### 5.4 Coordinador Académico — `_LayoutPanel`
- **Selector de compañía** (si tiene varias).
- **Sidebar:** Resumen · Aprobaciones (badge de pendientes) · Publicaciones · Comentarios · Contenido.

### 5.5 Administrador — `_LayoutPanel`
- **Sidebar:** Resumen · Usuarios · Compañías · Publicaciones · Categorías · Niveles · Recursos · Comentarios · Auditoría.

---

## 6. Dashboards por rol

### 6.1 Dashboard Administrador (global)
- **KPIs:** Publicaciones · Usuarios · Pendientes · Comentarios.
- **Paneles:** Publicaciones recientes (tabla con estado) · Aprobaciones pendientes (acción rápida) · accesos a Usuarios, Compañías, Taxonomías, Recursos, Comentarios, Auditoría.

### 6.2 Dashboard Coordinador Académico (por compañía)
- **KPIs:** Publicaciones · Pendientes · Tutores · Comentarios (de su compañía).
- **Paneles:** Aviso de pendientes de aprobación · Tabla de aprobaciones (Aprobar/Rechazar/Previsualizar) · gestión de publicaciones/comentarios/contenido de su compañía.

### 6.3 Dashboard Tutor Académico
- **Paneles:** Mis publicaciones (estado + editar) · Formulario de nueva publicación (título, resumen, nivel, categoría, contenido, PDF) · Recursos · Comentarios.

### 6.4 Dashboard Lector (Mi cuenta)
- **Paneles:** Tarjeta de perfil (editar) · Mis comentarios · Mis descargas.

---

## 7. Mapa de navegación

```
                         ┌─────────────────────────────┐
                         │      PORTAL PÚBLICO          │  (_LayoutPublico)
   Invitado ───────────► │  Inicio · Explorar · Detalle │
                         │  Recursos · Búsqueda         │
                         └───────────┬─────────────────┘
                                     │  Iniciar sesión
                                     ▼
                         ┌─────────────────────────────┐
                         │   M02 · Autenticación        │
                         │  (login / activación / reset)│
                         └───────────┬─────────────────┘
                                     │  redirección por rol (F7)
        ┌───────────────┬───────────┼────────────────┬───────────────┐
        ▼               ▼           ▼                ▼               ▼
   Dashboard       Dashboard    Dashboard        Mi cuenta      (vuelve a
   Admin           Coordinador  Tutor            (Lector)        portal)
   (_LayoutPanel)  (_LayoutPanel)(_LayoutPanel)  (_LayoutPanel)
```
- **Salida:** desde cualquier panel, "Salir al portal" regresa al **Inicio** público.
- **Dos layouts** gobiernan la navegación: público vs. panel (nunca se mezclan).

---

## 8. Dependencias entre módulos

### 8.1 Diagrama de dependencias
```
                 ┌──────────────────────────┐
                 │  M02 Seguridad/Identidad │  (base de todo lo privado)
                 └──────────────┬───────────┘
                                │
        ┌───────────────┬───────┴───────┬───────────────┐
        ▼               ▼               ▼               ▼
   M03 Usuarios    M04 Compañías   M11 Dashboards   M12 Perfil
        │               │
        └──────┬────────┘
               ▼
        M05 Publicaciones ──depende──► M07 Taxonomías (categorías/niveles)
               │   │   │
               │   │   └──► M06 Recursos
               │   └──────► M08 Comentarios
               ▼
        M01 Portal público (consume contenido publicado)

   M09 Notificaciones  ◄── disparado por: M03 (invitación), M05 (flujo editorial)
   M10 Auditoría       ◄── observa: M03, M04, M05, M06, M08 (acciones sensibles)
```

### 8.2 Matriz de dependencias (fila depende de columna)
| ↓ depende de → | M02 | M03 | M04 | M05 | M06 | M07 | M08 |
|---|:--:|:--:|:--:|:--:|:--:|:--:|:--:|
| **M01 Portal** | – | – | – | ✔ | ✔ | ✔ | ✔ |
| **M03 Usuarios** | ✔ | – | ✔ | – | – | – | – |
| **M04 Compañías** | ✔ | – | – | – | – | – | – |
| **M05 Publicaciones** | ✔ | ✔ | ✔ | – | ✔ | ✔ | ✔ |
| **M06 Recursos** | ✔ | – | ✔ | ✔ | – | ✔ | – |
| **M08 Comentarios** | ✔ | ✔ | – | ✔ | – | – | – |
| **M09 Notificaciones** | ✔ | ✔ | – | ✔ | – | – | – |
| **M10 Auditoría** | observa todos los módulos de gestión |||||||
| **M11 Dashboards** | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ |

---

## 9. Matriz de permisos (rol × acción)

| Acción | Invitado | Lector | Tutor | Coordinador | Admin |
|---|:--:|:--:|:--:|:--:|:--:|
| Leer contenido publicado | ✔ | ✔ | ✔ | ✔ | ✔ |
| Buscar / explorar | ✔ | ✔ | ✔ | ✔ | ✔ |
| Descargar recurso público | ✔ | ✔ | ✔ | ✔ | ✔ |
| Descargar recurso autorizado | – | ✔ | ✔ | ✔ | ✔ |
| Comentar | – | ✔ | ✔ | ✔ | ✔ |
| Crear / editar publicación propia | – | – | ✔ | ✔ | ✔ |
| Enviar a aprobación | – | – | ✔ | ✔ | ✔ |
| Aprobar / rechazar | – | – | – | ✔ (su compañía) | ✔ |
| Moderar comentarios | – | – | – | ✔ (su compañía) | ✔ |
| Gestionar usuarios | – | – | – | – | ✔ |
| Crear cuentas / invitaciones | – | – | – | – | ✔ |
| Gestionar compañías | – | – | – | – | ✔ |
| Gestionar taxonomías | – | – | – | – | ✔ |
| Ver auditoría | – | – | – | – | ✔ |

---

## 10. Reglas de negocio transversales

1. **Acotamiento por compañía:** Coordinador y Tutor solo operan sobre datos de sus compañías; el Admin es global. Toda acción de gestión valida la pertenencia a la compañía.
2. **Ciclo de cuenta:** las cuentas las crea el Admin; activación obligatoria por correo; enlace válido **15 días**; sin activar, la cuenta no puede iniciar sesión.
3. **Política de contraseñas:** complejidad estándar de Identity **+ prohibición de reutilizar las últimas 3**.
4. **Visibilidad pública:** solo publicaciones en estado **Publicado** son visibles al Invitado; el resto vive en los paneles.
5. **Trazabilidad:** las acciones sensibles (altas, aprobaciones, cambios de estado, moderación) quedan en Auditoría.
6. **Recursos protegidos:** la marca "Acceso autorizado" exige autenticación real; nunca se entrega el archivo a un Invitado.

---

## Anexo · Máquina de estados de la publicación
```
BORRADOR ──enviar──► PENDIENTE ──aprobar──► PUBLICADO ──archivar──► ARCHIVADO
   ▲                     │                                   │
   │                     └──rechazar──► RECHAZADO            │
   └──────────── (editar) ◄────────────────┘                │
   └──────────────────────────────── (re-editar) ◄──────────┘
```

---

*Fin del documento funcional. Próximo entregable sugerido (sin código): modelo de datos lógico (entidades y relaciones) derivado de estos módulos, o el diseño detallado del módulo de Seguridad (Identity + JWT + activación por correo).*
