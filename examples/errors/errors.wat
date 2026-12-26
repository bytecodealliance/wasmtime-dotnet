(module
  (import "host" "price"
    (func $price (param i32) (result i32)))

  ;; Asks the host for the price, so the callback can fail.
  (func $total (export "total")
    (param $product i32) (param $count i32) (result i32)
    local.get $product
    call $price
    local.get $count
    i32.mul)

  ;; Traps when the second number is zero.
  (func $divide (export "divide") (param i32 i32) (result i32)
    local.get 0
    local.get 1
    i32.div_s)
)
