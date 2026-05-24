<#
.SYNOPSIS
    Demo de flujo completo de RestaurantesApp imprimiendo cada paso en consola.

.DESCRIPTION
    Recorre: login admin -> crear restaurante -> crear categoria/menu -> crear producto
    -> login customer -> hacer pedido -> avanzar estados (confirm -> preparing -> ready).

.PARAMETER BaseUrl
    URL base del backend.
      - Monolito (dotnet run):  http://localhost:5093   (default)
      - Gateway (docker compose): http://localhost:8080

.EXAMPLE
    ./demo-flujo.ps1
    ./demo-flujo.ps1 -BaseUrl http://localhost:8080
#>
param(
    [string]$BaseUrl = "http://localhost:5093"
)

$ErrorActionPreference = "Stop"

# ---------- helpers de impresion ----------
function Step([string]$msg)    { Write-Host "`n=== $msg ===" -ForegroundColor Cyan }
function Ok([string]$msg)       { Write-Host "  [OK] $msg"   -ForegroundColor Green }
function Info([string]$msg)     { Write-Host "  $msg"        -ForegroundColor Gray }
function Fail([string]$msg)     { Write-Host "  [ERROR] $msg" -ForegroundColor Red }

$script:Headers = @{ "Content-Type" = "application/json" }

function Invoke-Api {
    param(
        [string]$Method,
        [string]$Path,
        $Body = $null
    )
    $uri = "$BaseUrl$Path"
    $params = @{ Method = $Method; Uri = $uri; Headers = $script:Headers }
    if ($null -ne $Body) { $params.Body = ($Body | ConvertTo-Json -Depth 6) }
    return Invoke-RestMethod @params
}

function Set-Token([string]$token) {
    $script:Headers = @{ "Content-Type" = "application/json"; "Authorization" = "Bearer $token" }
}
function Clear-Token {
    $script:Headers = @{ "Content-Type" = "application/json" }
}

Write-Host "Backend: $BaseUrl" -ForegroundColor Yellow

# ---------- 0. Verificar que el backend responde ----------
Step "0. Verificando backend"
try {
    Invoke-RestMethod -Method Get -Uri "$BaseUrl/api/catalog/restaurants" | Out-Null
    Ok "El backend responde"
} catch {
    Fail "No se pudo conectar a $BaseUrl"
    Fail "Levanta el monolito con:  dotnet run --project src/Host/RestaurantesApp.Host"
    Fail "o el gateway con:         docker compose up --build   (y usa -BaseUrl http://localhost:8080)"
    exit 1
}

# ---------- 1. Login como admin ----------
Step "1. Login como administrador (admin@local)"
$adminLogin = Invoke-Api -Method Post -Path "/api/identity/login" -Body @{ email = "admin@local"; password = "admin123" }
$adminToken = $adminLogin.token
Ok "Token recibido: $($adminToken.Substring(0, [Math]::Min(12,$adminToken.Length)))..."
Info "Roles: $($adminLogin.roles -join ', ')"

# ---------- 2. Crear restaurante ----------
Step "2. Crear restaurante"
Set-Token $adminToken
$rest = Invoke-Api -Method Post -Path "/api/catalog/restaurants" -Body @{ name = "Pizzeria Don Claudio"; address = "Av. Siempreviva 742" }
$restaurantId = $rest.id
Ok "Restaurante creado"
Info "restaurantId = $restaurantId"

# ---------- 3. Crear categoria (auto-crea el menu) ----------
Step "3. Crear categoria 'Pizzas' (esto auto-crea el menu)"
$menuId = [guid]::NewGuid().ToString()
Info "menuId generado = $menuId"
$cat = Invoke-Api -Method Post -Path "/api/catalog/restaurants/$restaurantId/menus/$menuId/categories" -Body @{ name = "Pizzas"; displayOrder = 1 }
$categoryId = $cat.id
Ok "Categoria creada"
Info "categoryId = $categoryId"

# ---------- 4. Crear producto ----------
Step "4. Agregar producto 'Margherita'"
$prod = Invoke-Api -Method Post -Path "/api/catalog/restaurants/$restaurantId/menus/$menuId/categories/$categoryId/products" -Body @{ name = "Margherita"; description = "Clasica con tomate y mozzarella"; price = 12.50; currency = "USD"; displayOrder = 1 }
$productId = $prod.id
Ok "Producto creado"
Info "productId = $productId  (precio: 12.50 USD)"

# ---------- 5. Login como cliente ----------
Step "5. Login como cliente (alice@local)"
Clear-Token
$aliceLogin = Invoke-Api -Method Post -Path "/api/identity/login" -Body @{ email = "alice@local"; password = "alice123" }
$aliceToken = $aliceLogin.token
Ok "Token de cliente recibido"
Info "Roles: $($aliceLogin.roles -join ', ')"

# ---------- 6. Hacer pedido ----------
Step "6. Cliente hace un pedido (2x Margherita, pago con tarjeta)"
Set-Token $aliceToken
$order = Invoke-Api -Method Post -Path "/api/orders/" -Body @{
    restaurantId  = $restaurantId
    menuId        = $menuId
    paymentMethod = "Card"
    lines         = @(@{ productId = $productId; categoryId = $categoryId; quantity = 2 })
}
$orderId = $order.id
Ok "Pedido creado"
Info "orderId = $orderId"

# ---------- 7. Consultar estado inicial ----------
Step "7. Consultar estado del pedido"
$state = Invoke-Api -Method Get -Path "/api/orders/$orderId"
Ok "Estado actual: $($state.status)"

# ---------- 8. Restaurante avanza el pedido ----------
Step "8. El restaurante procesa el pedido (login admin)"
Clear-Token
$adminLogin2 = Invoke-Api -Method Post -Path "/api/identity/login" -Body @{ email = "admin@local"; password = "admin123" }
Set-Token $adminLogin2.token

Info "-> Confirmando pedido..."
Invoke-RestMethod -Method Post -Uri "$BaseUrl/api/orders/$orderId/confirm" -Headers $script:Headers | Out-Null
$state = Invoke-Api -Method Get -Path "/api/orders/$orderId"
Ok "Estado: $($state.status)"

Info "-> Iniciando preparacion..."
Invoke-RestMethod -Method Post -Uri "$BaseUrl/api/orders/$orderId/start-preparing" -Headers $script:Headers | Out-Null
$state = Invoke-Api -Method Get -Path "/api/orders/$orderId"
Ok "Estado: $($state.status)"

Info "-> Marcando listo para retiro..."
Invoke-RestMethod -Method Post -Uri "$BaseUrl/api/orders/$orderId/mark-ready" -Headers $script:Headers | Out-Null
$state = Invoke-Api -Method Get -Path "/api/orders/$orderId"
Ok "Estado: $($state.status)"

# ---------- 9. Historial ----------
Step "9. Historial de transiciones del pedido"
$history = Invoke-Api -Method Get -Path "/api/orders/$orderId/history"
$history | ConvertTo-Json -Depth 6 | Write-Host

Write-Host "`n=== FLUJO COMPLETADO CON EXITO ===" -ForegroundColor Green
Write-Host "Resumen: restaurante -> menu -> producto -> pedido -> Pending -> Confirmed -> Preparing -> Ready`n" -ForegroundColor Green
