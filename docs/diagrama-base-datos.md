# Diagrama relacional de la base de datos `mesa_ayuda`

GitHub dibuja este diagrama automáticamente (Mermaid).

```mermaid
erDiagram
    CATEGORIAS ||--o{ TICKETS : "clasifica"
    PRIORIDADES ||--o{ TICKETS : "prioriza"
    ESTADOS ||--o{ TICKETS : "estado actual"
    TECNICOS |o--o{ TICKETS : "es responsable de"
    TICKETS ||--o{ CAMBIOS_ESTADO : "registra"
    TICKETS ||--o{ COMENTARIOS : "recibe"
    TICKETS ||--o{ CIERRES : "se cierra con"
    TECNICOS ||--o{ CIERRES : "resuelve"
    ESTADOS ||--o{ CAMBIOS_ESTADO : "estado anterior"
    ESTADOS ||--o{ CAMBIOS_ESTADO : "estado nuevo"

    CATEGORIAS {
        int id PK
        varchar nombre UK
    }
    PRIORIDADES {
        int id PK
        varchar nombre UK
        int orden
    }
    ESTADOS {
        int id PK
        varchar nombre UK
        bool es_inicial
        bool es_cerrado
    }
    TECNICOS {
        int id PK
        varchar nombre
        varchar especialidad
        bool activo
    }
    TICKETS {
        int id PK
        varchar titulo
        text descripcion
        int categoria_id FK
        int prioridad_id FK
        int estado_id FK
        int tecnico_id FK "NULL = sin asignar"
        datetime fecha_creacion
        datetime fecha_cierre "NULL = sin cierre vigente"
    }
    CAMBIOS_ESTADO {
        int id PK
        int ticket_id FK
        int estado_anterior_id FK
        int estado_nuevo_id FK
        datetime fecha
        varchar motivo
    }
    COMENTARIOS {
        int id PK
        int ticket_id FK
        text texto
        datetime fecha
    }
    CIERRES {
        int id PK
        int ticket_id FK
        int tecnico_id FK
        datetime fecha_cierre
        text explicacion_resolucion
    }
```

## Cardinalidades
| Relación | Cardinalidad | Significado |
|---|---|---|
| categorías → tickets | 1 a N | Una categoría puede clasificar muchos tickets; cada ticket tiene exactamente una. |
| prioridades → tickets | 1 a N | Igual que categorías. |
| estados → tickets | 1 a N | Cada ticket está en un único estado actual. |
| técnicos → tickets | 0..1 a N | Un técnico puede tener varios tickets; un ticket puede estar sin técnico (`tecnico_id` nulo). |
| tickets → cambios_estado | 1 a N | Cada cambio de estado pertenece a un ticket; un ticket puede no tener ninguno. |
| tickets → comentarios | 1 a N | Un ticket puede tener muchos comentarios. |
| tickets → cierres | 1 a N | Un ticket cerrado, reabierto y cerrado otra vez tiene varios cierres. |
| técnicos → cierres | 1 a N | Cada cierre guarda qué técnico resolvió el ticket. |
