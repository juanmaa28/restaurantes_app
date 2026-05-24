const fs = require("fs");
const {
  Document, Packer, Paragraph, TextRun, Table, TableRow, TableCell,
  AlignmentType, LevelFormat, HeadingLevel, BorderStyle, WidthType, ShadingType,
  TableOfContents, PageBreak, PageNumber, Header, Footer, VerticalAlign
} = require("docx");

// ---------- helpers ----------
const ACCENT = "2E5AA8";
const LIGHT = "DCE6F4";
const GREY = "F2F2F2";

const border = { style: BorderStyle.SINGLE, size: 1, color: "BBBBBB" };
const borders = { top: border, bottom: border, left: border, right: border,
  insideHorizontal: border, insideVertical: border };

function P(text, opts = {}) {
  return new Paragraph({
    spacing: { after: opts.after ?? 120, line: 276 },
    alignment: opts.align,
    children: [new TextRun({ text, bold: opts.bold, italics: opts.italics, color: opts.color, size: opts.size })],
  });
}

function H1(text) { return new Paragraph({ heading: HeadingLevel.HEADING_1, children: [new TextRun(text)] }); }
function H2(text) { return new Paragraph({ heading: HeadingLevel.HEADING_2, children: [new TextRun(text)] }); }
function H3(text) { return new Paragraph({ heading: HeadingLevel.HEADING_3, children: [new TextRun(text)] }); }

function bullet(text, level = 0) {
  return new Paragraph({
    numbering: { reference: "bullets", level },
    spacing: { after: 60, line: 270 },
    children: [new TextRun(text)],
  });
}
// bullet with bold lead-in
function bulletLead(lead, rest, level = 0) {
  return new Paragraph({
    numbering: { reference: "bullets", level },
    spacing: { after: 60, line: 270 },
    children: [new TextRun({ text: lead, bold: true }), new TextRun({ text: rest })],
  });
}
function numbered(text) {
  return new Paragraph({
    numbering: { reference: "nums", level: 0 },
    spacing: { after: 60, line: 270 },
    children: [new TextRun(text)],
  });
}

function cell(text, { head = false, w, bold = false } = {}) {
  return new TableCell({
    borders,
    width: { size: w, type: WidthType.DXA },
    shading: { fill: head ? ACCENT : "FFFFFF", type: ShadingType.CLEAR },
    margins: { top: 60, bottom: 60, left: 110, right: 110 },
    verticalAlign: VerticalAlign.CENTER,
    children: [new Paragraph({
      spacing: { after: 0, line: 260 },
      children: [new TextRun({ text, bold: head || bold, color: head ? "FFFFFF" : "000000", size: 20 })],
    })],
  });
}

function table(headers, rows, widths) {
  const total = widths.reduce((a, b) => a + b, 0);
  const headRow = new TableRow({ tableHeader: true,
    children: headers.map((h, i) => cell(h, { head: true, w: widths[i] })) });
  const bodyRows = rows.map((r, ri) => new TableRow({
    children: r.map((c, i) => new TableCell({
      borders,
      width: { size: widths[i], type: WidthType.DXA },
      shading: { fill: ri % 2 ? GREY : "FFFFFF", type: ShadingType.CLEAR },
      margins: { top: 60, bottom: 60, left: 110, right: 110 },
      verticalAlign: VerticalAlign.CENTER,
      children: [new Paragraph({ spacing: { after: 0, line: 260 },
        children: [new TextRun({ text: c, size: 20 })] })],
    })),
  }));
  return new Table({ width: { size: total, type: WidthType.DXA }, columnWidths: widths, rows: [headRow, ...bodyRows] });
}

// monospace-ish code/diagram block
function code(lines) {
  return lines.map((l, idx) => new Paragraph({
    spacing: { after: idx === lines.length - 1 ? 120 : 0, line: 240 },
    shading: { fill: "F5F5F5", type: ShadingType.CLEAR },
    indent: { left: 120 },
    children: [new TextRun({ text: l === "" ? " " : l, font: "Consolas", size: 18 })],
  }));
}

function quote(text) {
  return new Paragraph({
    spacing: { before: 80, after: 120, line: 276 },
    indent: { left: 360 },
    border: { left: { style: BorderStyle.SINGLE, size: 18, color: ACCENT, space: 12 } },
    children: [new TextRun({ text, italics: true, color: "444444" })],
  });
}

const CW = 9360; // content width US Letter, 1" margins

// ============================================================
const children = [];

// ---------- PORTADA ----------
children.push(new Paragraph({ spacing: { before: 2600, after: 0 }, alignment: AlignmentType.CENTER,
  children: [new TextRun({ text: "Informe de Arquitectura", bold: true, size: 56, color: ACCENT })] }));
children.push(new Paragraph({ alignment: AlignmentType.CENTER, spacing: { after: 200 },
  children: [new TextRun({ text: "Microservicios y Domain-Driven Design", bold: true, size: 36, color: "333333" })] }));
children.push(new Paragraph({ alignment: AlignmentType.CENTER, spacing: { after: 600 },
  children: [new TextRun({ text: "RestaurantesApp — Plataforma de pedidos de comida", size: 26, color: "666666" })] }));
children.push(new Paragraph({ alignment: AlignmentType.CENTER, spacing: { after: 80 },
  children: [new TextRun({ text: "Documento técnico-arquitectural", size: 22, italics: true, color: "888888" })] }));
children.push(new Paragraph({ alignment: AlignmentType.CENTER,
  children: [new TextRun({ text: ".NET 10  ·  C#  ·  Clean Architecture  ·  CQRS  ·  DDD", size: 20, color: "888888" })] }));
children.push(new Paragraph({ children: [new PageBreak()] }));

// ---------- TOC ----------
children.push(H1("Tabla de contenido"));
children.push(new TableOfContents("Tabla de contenido", { hyperlink: true, headingStyleRange: "1-3" }));
children.push(new Paragraph({ children: [new PageBreak()] }));

// ====================== 1. INTRODUCCION ======================
children.push(H1("1. Introducción y propósito"));
children.push(P("Este documento describe la arquitectura de software de RestaurantesApp, centrándose exclusivamente en dos pilares de diseño: la arquitectura de microservicios y el Domain-Driven Design (DDD). El objetivo es dejar en claro por qué la aplicación cumple con los principios de DDD, cómo está constituido internamente cada servicio y qué responsabilidad tiene cada una de las capas que lo componen."));
children.push(P("RestaurantesApp es una plataforma de pedidos de comida a domicilio. Sin embargo, este informe no se ocupa de la funcionalidad de negocio en detalle, sino de la estructura arquitectónica que la sostiene. La aplicación está construida sobre .NET 10 y combine cuatro patrones de diseño de forma simultánea: Domain-Driven Design, Clean Architecture, CQRS (separación de comandos y consultas) y una arquitectura de microservicios orientada a eventos."));

children.push(H2("1.1. Patrones arquitecturales aplicados"));
children.push(table(
  ["Patrón", "Rol dentro de la aplicación"],
  [
    ["Domain-Driven Design", "Organiza el sistema alrededor del dominio del negocio mediante bounded contexts, aggregates y value objects."],
    ["Clean Architecture", "Define capas concéntricas donde las dependencias apuntan siempre hacia el dominio."],
    ["CQRS", "Separa las operaciones que modifican datos (Commands) de las que solo leen (Queries)."],
    ["Microservicios", "Cada bounded context puede desplegarse como un servicio independiente."],
    ["Arquitectura orientada a eventos", "Los servicios se comunican de forma asíncrona mediante eventos de integración."],
  ],
  [3000, 6360]
));

// ====================== 2. DDD ======================
children.push(new Paragraph({ children: [new PageBreak()] }));
children.push(H1("2. Domain-Driven Design (DDD)"));
children.push(P("Domain-Driven Design es un enfoque de diseño de software que coloca el dominio del negocio en el centro del sistema. En lugar de organizar el código por aspectos técnicos (controladores, vistas, tablas), se organiza alrededor de los conceptos y reglas del negocio. A continuación se explica cada bloque de construcción de DDD y, fundamentalmente, dónde y cómo se materializa en RestaurantesApp."));

children.push(H2("2.1. Bounded Contexts (contextos delimitados)"));
children.push(P("Un bounded context es una frontera explícita dentro de la cual un modelo de dominio tiene un significado preciso y coherente. RestaurantesApp está dividida en seis contextos delimitados, cada uno con su propio lenguaje, sus propias reglas y su propia base de datos:"));
children.push(table(
  ["Bounded Context", "Responsabilidad del dominio"],
  [
    ["Catalog", "Restaurantes, menús, categorías y productos."],
    ["Ordering", "Ciclo de vida del pedido (creación, confirmación, preparación, entrega)."],
    ["Payments", "Procesamiento y autorización de pagos."],
    ["Delivery", "Asignación de repartidores y seguimiento de entregas."],
    ["Identity", "Usuarios, roles, autenticación y autorización."],
    ["Notifications", "Envío de notificaciones en respuesta a eventos del sistema."],
  ],
  [2600, 6760]
));
children.push(quote("Cada contexto es autónomo: tiene sus propios aggregates, su propia persistencia y no comparte modelo de dominio con los demás. Esto evita el acoplamiento y permite que cada contexto evolucione de forma independiente."));

children.push(H2("2.2. Aggregates y Aggregate Roots"));
children.push(P("Un aggregate es un grupo de objetos de dominio que se tratan como una unidad. La raíz del aggregate (aggregate root) es el único punto de entrada: protege las reglas de negocio (invariantes) y garantiza que el aggregate siempre quede en un estado válido. En RestaurantesApp los aggregate roots son:"));
children.push(table(
  ["Contexto", "Aggregate Root", "Qué representa"],
  [
    ["Catalog", "Restaurant", "El restaurante con todo su menú."],
    ["Ordering", "Order", "El pedido completo."],
    ["Payments", "Payment", "El pago asociado a un pedido."],
    ["Delivery", "Courier", "El repartidor."],
    ["Delivery", "Delivery", "La entrega de un pedido."],
    ["Identity", "User", "El usuario del sistema."],
  ],
  [1800, 2400, 5160]
));
children.push(P("Las reglas de negocio viven dentro de estos aggregates. Por ejemplo, el aggregate Payment impide reembolsar un pago que no esté aprobado, y el aggregate Restaurant impide crear un restaurante sin nombre o sin dirección. Ninguna capa externa puede saltarse estas reglas, porque el estado interno está protegido y solo se modifica a través de los métodos del aggregate.", { bold: false }));

children.push(H2("2.3. Entities (entidades)"));
children.push(P("Una entity tiene identidad propia pero vive dentro de un aggregate; nunca se accede a ella de forma aislada, sino siempre a través de su raíz. Las entidades de la aplicación son:"));
children.push(table(
  ["Entity", "Pertenece a", "Descripción"],
  [
    ["Menu", "Restaurant", "Un menú dentro del restaurante."],
    ["Category", "Menu", "Una categoría dentro del menú."],
    ["Product", "Category", "Un producto dentro de la categoría."],
    ["OrderLine", "Order", "Cada renglón (producto pedido) del pedido."],
    ["OrderStateTransition", "Order", "Cada cambio de estado registrado en el historial."],
  ],
  [2400, 2200, 4760]
));

children.push(H2("2.4. Value Objects (objetos de valor)"));
children.push(P("Un value object es una pieza que importa por su valor y no por su identidad; es inmutable, se compara por su contenido y lleva su propia validación. RestaurantesApp utiliza value objects tanto para conceptos del negocio como para identificadores fuertes:"));
children.push(bulletLead("Money", " — un monto junto con su moneda; garantiza que no existan importes con moneda inválida."));
children.push(bulletLead("EmailAddress", " — un correo electrónico validado en el momento de su creación."));
children.push(bulletLead("PasswordHash", " — una contraseña ya encriptada (nunca se almacena texto plano)."));
children.push(bulletLead("RoleName", " — un rol válido del sistema (Customer, Courier, etc.)."));
children.push(bulletLead("Identificadores fuertes", " — RestaurantId, OrderId, ProductId, UserId, etc. En lugar de usar un Guid genérico, cada identificador es su propio tipo, lo que evita confundir el id de un pedido con el de un restaurante: el compilador lo impide."));

children.push(H2("2.5. Domain Events (eventos de dominio)"));
children.push(P("Un evento de dominio es un aviso de que algo relevante ya ocurrió dentro del negocio (por ejemplo, RestaurantCreatedEvent o PaymentApprovedEvent). Se originan dentro de los aggregates y permiten que el sistema reaccione a los hechos sin acoplar a quien los provoca con quien los consume. La aplicación distingue dos tipos:"));
children.push(bulletLead("Eventos de dominio (in-process)", " — se quedan dentro del mismo servicio, en memoria. Sirven para reaccionar internamente."));
children.push(bulletLead("Eventos de integración", " — viajan entre servicios a través del broker de mensajería (RabbitMQ) y permiten que un contexto reaccione a lo que ocurrió en otro."));

children.push(H2("2.6. Por qué la aplicación cumple con DDD"));
children.push(P("La aplicación satisface los principios fundamentales de Domain-Driven Design por las siguientes razones concretas:"));
children.push(numbered("El código está organizado por dominio, no por aspectos técnicos: la estructura de carpetas refleja los bounded contexts (Catalog, Ordering, Payments…) y no categorías genéricas como “controllers” o “models”."));
children.push(numbered("Existen fronteras explícitas entre contextos: cada bounded context es independiente, con su propio modelo y su propia persistencia, sin compartir entidades de dominio."));
children.push(numbered("Las reglas de negocio están encapsuladas en los aggregates: las invariantes se protegen dentro del aggregate root y no pueden vulnerarse desde fuera."));
children.push(numbered("Se utilizan value objects para los conceptos del negocio: Money, EmailAddress o los identificadores fuertes aportan validación y seguridad de tipos."));
children.push(numbered("El dominio es independiente de la infraestructura: la capa de dominio no conoce bases de datos, HTTP ni mensajería. Esto es la esencia de DDD táctico combinado con Clean Architecture."));
children.push(numbered("Se comunican mediante eventos: los contextos colaboran a través de eventos de dominio e integración, manteniendo bajo acoplamiento."));

// ====================== 3. MICROSERVICIOS ======================
children.push(new Paragraph({ children: [new PageBreak()] }));
children.push(H1("3. Arquitectura de microservicios"));
children.push(P("Una arquitectura de microservicios descompone la aplicación en servicios pequeños, autónomos y desplegables de forma independiente, cada uno responsable de una capacidad de negocio. En RestaurantesApp, cada bounded context se corresponde con un microservicio. Esta correspondencia uno-a-uno entre contexto de DDD y servicio es precisamente lo que hace que la separación sea limpia y sostenible."));

children.push(H2("3.1. Servicios que componen el sistema"));
children.push(table(
  ["Servicio", "Tipo", "Puerto", "Responsabilidad"],
  [
    ["Gateway", "API Gateway (YARP)", "8080", "Único punto de entrada; enruta al servicio correspondiente."],
    ["Identity", "Web API", "8085", "Autenticación, usuarios y roles."],
    ["Catalog", "Web API", "8081", "Restaurantes y menús."],
    ["Ordering", "Web API", "8082", "Pedidos."],
    ["Payments", "Web API", "8083", "Pagos."],
    ["Delivery", "Web API", "8084", "Entregas y repartidores."],
    ["Notifications", "Worker Service", "—", "Consume eventos y envía notificaciones (sin API HTTP)."],
  ],
  [1900, 2300, 1100, 4060]
));

children.push(H2("3.2. Comunicación entre servicios"));
children.push(P("Los servicios se comunican de dos formas complementarias:"));
children.push(bulletLead("Comunicación síncrona (HTTP)", " — se usa cuando un servicio necesita una respuesta inmediata. Por ejemplo, Ordering consulta a Catalog para validar un producto, y todos los servicios consultan a Identity para validar el token del usuario."));
children.push(bulletLead("Comunicación asíncrona (eventos / RabbitMQ)", " — se usa para notificar hechos sin esperar respuesta. Por ejemplo, cuando Ordering publica que se creó un pedido, Payments y Notifications reaccionan de forma independiente."));
children.push(P("El siguiente diagrama resume la topología del sistema:"));
children.push(...code([
  "                       Cliente externo",
  "                            |",
  "                      [ Gateway :8080 ]   (YARP)",
  "      ___________________|__________________________",
  "     |        |         |          |          |",
  "  Identity  Catalog  Ordering   Payments   Delivery",
  "   :8085     :8081     :8082      :8083      :8084",
  "     |________|_________|__________|__________|",
  "                        |   (publish / subscribe)",
  "                 [ RabbitMQ :5672 ] <----- Notifications",
  "                                            (Worker)",
]));

children.push(H2("3.3. API Gateway"));
children.push(P("El Gateway, implementado con YARP (reverse proxy), es el único punto de entrada para el cliente externo. Recibe todas las peticiones y las reenvía al servicio interno correspondiente según la ruta. Esto oculta la topología interna, centraliza el acceso y permite que los servicios cambien de ubicación sin afectar a los clientes."));

children.push(H2("3.4. Base de datos por servicio"));
children.push(P("Cada servicio es dueño de sus propios datos y ningún otro servicio accede directamente a ellos. Este principio (database per service) es fundamental en microservicios: garantiza el desacoplamiento y evita que un servicio dependa del esquema interno de otro. La única manera de obtener datos ajenos es a través de la API pública o de los eventos del otro servicio."));

children.push(H2("3.5. Descubrimiento de servicios y salud"));
children.push(bulletLead("Service discovery", " — los servicios se localizan entre sí por su nombre dentro de la red interna (DNS del orquestador), no por direcciones fijas."));
children.push(bulletLead("Health checks", " — cada API expone los endpoints /health/live (¿el proceso responde?) y /health/ready (¿está listo para recibir tráfico?), que permiten al orquestador supervisar el estado de cada servicio."));

// ====================== 4. CAPAS ======================
children.push(new Paragraph({ children: [new PageBreak()] }));
children.push(H1("4. Constitución interna de cada servicio: las capas"));
children.push(P("Aquí se conectan DDD y Clean Architecture. Cada microservicio (bounded context) está construido internamente con cuatro capas concéntricas. La regla esencial es que las dependencias apuntan siempre hacia adentro: las capas externas conocen a las internas, pero nunca al revés. El dominio, en el centro, no sabe que existe una base de datos ni HTTP."));
children.push(...code([
  "  +-------------------------------------------+",
  "  |  Api            (la puerta - HTTP)        |",
  "  |  +-------------------------------------+  |",
  "  |  |  Infrastructure (las herramientas)  |  |",
  "  |  |  +-------------------------------+  |  |",
  "  |  |  |  Application (coordinacion)   |  |  |",
  "  |  |  |  +-------------------------+  |  |  |",
  "  |  |  |  |  Domain (las reglas)    |  |  |  |",
  "  |  |  |  +-------------------------+  |  |  |",
  "  |  |  +-------------------------------+  |  |",
  "  |  +-------------------------------------+  |",
  "  +-------------------------------------------+",
  "       Las dependencias apuntan hacia adentro",
]));

children.push(H2("4.1. Capa Domain (dominio)"));
children.push(P("Es el corazón del servicio. Contiene las reglas de negocio puras: aquello que sería verdad aunque la aplicación, la base de datos e Internet no existieran. No depende de ninguna tecnología externa."));
children.push(P("Contiene:", { bold: true, after: 60 }));
children.push(bullet("Aggregates y aggregate roots (Order, Payment, Restaurant…)."));
children.push(bullet("Entities (OrderLine, Menu, Product…)."));
children.push(bullet("Value objects (Money, EmailAddress, identificadores fuertes…)."));
children.push(bullet("Eventos de dominio."));
children.push(quote("Analogía: el chef. Conoce las recetas y las reglas (“la carne no se sirve cruda”) y nadie se las discute."));

children.push(H2("4.2. Capa Application (aplicación)"));
children.push(P("Coordina las operaciones, pero no define reglas de negocio: solo orquesta los pasos. Aquí se aplica CQRS, separando comandos (que modifican) de consultas (que solo leen)."));
children.push(P("Contiene las siguientes carpetas:", { bold: true, after: 60 }));
children.push(table(
  ["Carpeta", "Contenido", "¿Modifica datos?"],
  [
    ["Commands/", "Órdenes que cambian el estado, junto con sus handlers.", "Sí"],
    ["Queries/", "Consultas de lectura, sus handlers y los DTOs de respuesta.", "No"],
    ["Abstractions/", "Contratos (interfaces) de lo que la capa necesita del exterior.", "—"],
    ["IntegrationEvents/", "Eventos que el contexto publica hacia otros servicios.", "—"],
    ["IntegrationEventHandlers/", "Reacciones a eventos que llegan de otros servicios.", "Sí (vía comandos)"],
    ["Services/", "Lógica de coordinación reutilizable (p. ej. asignación de repartidor).", "Depende"],
  ],
  [2500, 5060, 1800]
));
children.push(P("Las Abstractions son un punto clave: la capa Application declara qué necesita (por ejemplo, “poder guardar un pago” mediante IPaymentRepository) sin decir cómo se hace. Esto se conoce como inversión de dependencias y es lo que mantiene al dominio independiente de la tecnología.", { after: 80 }));
children.push(quote("Analogía: el mozo. Toma el pedido, lo lleva a la cocina y trae el plato; coordina, pero no cocina ni inventa recetas."));

children.push(H2("4.3. Capa Infrastructure (infraestructura)"));
children.push(P("Contiene las implementaciones técnicas concretas que cumplen los contratos declarados en Application. Es la capa que toca el mundo real: bases de datos, mensajería, encriptación y APIs externas."));
children.push(P("Carpetas habituales:", { bold: true, after: 60 }));
children.push(bulletLead("Persistence/", " — implementación de los repositorios (cómo se guardan y leen los datos)."));
children.push(bulletLead("IntegrationEventHandlers/", " — reacciones técnicas a eventos entrantes."));
children.push(bulletLead("Carpetas específicas", " — según el servicio: Clients/ (Ordering, comunicación HTTP con Catalog), Authorizer/ (Payments, pasarela de pago), Routing/ (Delivery, selección de repartidor), Crypto/ y Tokens/ (Identity, seguridad)."));
children.push(bulletLead("DependencyInjection.cs", " — el “tablero de enchufes”: registra qué clase concreta responde a cada contrato. Es el único lugar donde se elige la tecnología."));
children.push(P("Como toda implementación está detrás de un contrato, cambiar la tecnología (por ejemplo, pasar de almacenamiento en memoria a PostgreSQL) solo afecta a esta capa: se escribe la nueva clase y se modifica una línea en DependencyInjection.cs, sin tocar el dominio ni la aplicación.", { after: 80 }));
children.push(quote("Analogía: la cocina y los proveedores. La heladera (base de datos), el teléfono al proveedor (APIs externas), la máquina de tarjetas (pasarela de pago)."));

children.push(H2("4.4. Capa Api"));
children.push(P("Es la puerta de entrada del servicio por HTTP. Traduce una petición web en una acción interna (un comando o una consulta) y devuelve la respuesta. No contiene lógica de negocio."));
children.push(P("Contiene:", { bold: true, after: 60 }));
children.push(bullet("La definición de los endpoints (rutas REST)."));
children.push(bullet("La asociación de cada ruta con su comando o consulta."));
children.push(bullet("Las reglas de autorización de cada endpoint (qué rol puede acceder)."));
children.push(quote("Analogía: la puerta del local y el cartel del menú. Por donde entra el cliente y donde ve qué puede pedir."));

children.push(H2("4.5. La capa de hosting (ejecutable del servicio)"));
children.push(P("Por encima de las cuatro capas, cada microservicio tiene un proyecto ejecutable (host) que las ensambla: registra las dependencias, configura la autenticación, conecta el bus de eventos (RabbitMQ) y expone los endpoints y los health checks. Es el punto de arranque de cada servicio independiente. El servicio de Notifications es un caso especial: en lugar de una Api, su host es un Worker Service que solo consume eventos, sin exponer HTTP."));

children.push(H2("4.6. Recorrido de una petición a través de las capas"));
children.push(P("Para ilustrar cómo colaboran las capas, este es el recorrido de la operación “crear un pedido”:"));
children.push(numbered("La capa Api recibe la petición HTTP y construye un comando (PlaceOrderCommand)."));
children.push(numbered("La capa Application coordina: valida el producto a través de un contrato, le pide al dominio que cree el pedido, lo guarda mediante el repositorio y publica el evento correspondiente."));
children.push(numbered("La capa Domain decide: el aggregate Order aplica sus reglas, comprueba las invariantes y calcula el total."));
children.push(numbered("La capa Infrastructure ejecuta: guarda el pedido en el almacenamiento real y publica el evento en RabbitMQ."));
children.push(P("En síntesis: la Api traduce, la Application coordina, el Domain decide y la Infrastructure ejecuta.", { bold: true }));

// ====================== 5. SINTESIS ======================
children.push(new Paragraph({ children: [new PageBreak()] }));
children.push(H1("5. Síntesis: cómo se relacionan microservicios y DDD"));
children.push(P("La fortaleza de la arquitectura de RestaurantesApp reside en cómo DDD y los microservicios se refuerzan mutuamente:"));
children.push(bulletLead("Cada bounded context se convierte en un microservicio", " — la frontera de negocio de DDD define exactamente el límite del servicio. No hay servicios artificiales: cada uno representa una capacidad de negocio coherente."));
children.push(bulletLead("Las capas internas garantizan la calidad de cada servicio", " — Clean Architecture mantiene el dominio puro y protegido dentro de cada microservicio, lo que facilita el mantenimiento y las pruebas."));
children.push(bulletLead("Los eventos de integración respetan las fronteras", " — los contextos colaboran sin compartir su modelo interno, comunicándose solo a través de eventos y APIs públicas."));
children.push(bulletLead("La independencia tecnológica es total", " — gracias a los contratos y a la inversión de dependencias, cada servicio puede cambiar su base de datos, su mensajería o su despliegue sin afectar a los demás ni a su propia lógica de negocio."));
children.push(P("De este modo, el diseño táctico de DDD (aggregates, entities, value objects) da forma al interior de cada servicio, mientras que el diseño estratégico de DDD (bounded contexts) da forma a la división en microservicios. El resultado es un sistema modular, desacoplado y alineado con el negocio.", { after: 120 }));

children.push(new Paragraph({ spacing: { before: 240 }, alignment: AlignmentType.CENTER,
  border: { top: { style: BorderStyle.SINGLE, size: 6, color: ACCENT, space: 8 } },
  children: [new TextRun({ text: "Fin del informe", italics: true, color: "888888", size: 20 })] }));

// ============================================================
const doc = new Document({
  creator: "RestaurantesApp",
  title: "Informe de Arquitectura - Microservicios y DDD",
  styles: {
    default: { document: { run: { font: "Calibri", size: 22, color: "222222" } } },
    paragraphStyles: [
      { id: "Heading1", name: "Heading 1", basedOn: "Normal", next: "Normal", quickFormat: true,
        run: { size: 32, bold: true, font: "Calibri", color: ACCENT },
        paragraph: { spacing: { before: 280, after: 160 }, outlineLevel: 0 } },
      { id: "Heading2", name: "Heading 2", basedOn: "Normal", next: "Normal", quickFormat: true,
        run: { size: 26, bold: true, font: "Calibri", color: "1F3864" },
        paragraph: { spacing: { before: 220, after: 120 }, outlineLevel: 1 } },
      { id: "Heading3", name: "Heading 3", basedOn: "Normal", next: "Normal", quickFormat: true,
        run: { size: 23, bold: true, font: "Calibri", color: "2E5AA8" },
        paragraph: { spacing: { before: 160, after: 100 }, outlineLevel: 2 } },
    ],
  },
  numbering: {
    config: [
      { reference: "bullets", levels: [
        { level: 0, format: LevelFormat.BULLET, text: "•", alignment: AlignmentType.LEFT,
          style: { paragraph: { indent: { left: 600, hanging: 280 } } } },
        { level: 1, format: LevelFormat.BULLET, text: "◦", alignment: AlignmentType.LEFT,
          style: { paragraph: { indent: { left: 1080, hanging: 280 } } } },
      ]},
      { reference: "nums", levels: [
        { level: 0, format: LevelFormat.DECIMAL, text: "%1.", alignment: AlignmentType.LEFT,
          style: { paragraph: { indent: { left: 600, hanging: 300 } } } },
      ]},
    ],
  },
  sections: [{
    properties: { page: {
      size: { width: 12240, height: 15840 },
      margin: { top: 1440, right: 1440, bottom: 1440, left: 1440 },
    }},
    footers: { default: new Footer({ children: [new Paragraph({
      alignment: AlignmentType.CENTER,
      children: [
        new TextRun({ text: "RestaurantesApp — Informe de Arquitectura  ·  Página ", size: 16, color: "999999" }),
        new TextRun({ children: [PageNumber.CURRENT], size: 16, color: "999999" }),
      ],
    })] }) },
    children,
  }],
});

Packer.toBuffer(doc).then(buf => {
  fs.writeFileSync("Informe-Arquitectura-Microservicios-DDD.docx", buf);
  console.log("OK: Informe-Arquitectura-Microservicios-DDD.docx (" + buf.length + " bytes)");
});
