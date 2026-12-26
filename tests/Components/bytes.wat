;; Component passing list<u8> in every direction: "echo" returns its argument straight from
;; the guest, while "reverse" hands it to the imported host function and returns the result.
;;
;; The memory and its bump allocator live in a module of their own, so that the host function
;; can be lowered against them before the module calling it is instantiated. Results are
;; returned through a fixed return area at address 0.
(component
  (import "host" (instance $h
    (export "reverse" (func (param "data" (list u8)) (result (list u8))))))

  (core module $libc
    (memory (export "memory") 8)
    (global $bump (mut i32) (i32.const 1024))

    (func (export "realloc") (param $old i32) (param $oldsz i32) (param $align i32) (param $newsz i32) (result i32)
      (local $r i32)
      (local.set $r (global.get $bump))
      (global.set $bump (i32.add (global.get $bump) (local.get $newsz)))
      (local.get $r))
  )
  (core instance $libc (instantiate $libc))

  (alias export $h "reverse" (func $reverse))
  (core func $reverse_core
    (canon lower (func $reverse)
      (memory (core memory $libc "memory"))
      (realloc (core func $libc "realloc"))))

  (core module $m
    (import "libc" "memory" (memory 8))
    (import "host" "reverse" (func $reverse (param i32 i32 i32)))

    (func (export "echo") (param $ptr i32) (param $len i32) (result i32)
      (i32.store (i32.const 0) (local.get $ptr))
      (i32.store offset=4 (i32.const 0) (local.get $len))
      (i32.const 0))

    (func (export "reverse") (param $ptr i32) (param $len i32) (result i32)
      (call $reverse (local.get $ptr) (local.get $len) (i32.const 0))
      (i32.const 0))
  )
  (core instance $i (instantiate $m
    (with "libc" (instance $libc))
    (with "host" (instance (export "reverse" (func $reverse_core))))))

  (func (export "echo") (param "data" (list u8)) (result (list u8))
    (canon lift (core func $i "echo")
      (memory (core memory $libc "memory"))
      (realloc (core func $libc "realloc"))))

  (func (export "reverse") (param "data" (list u8)) (result (list u8))
    (canon lift (core func $i "reverse")
      (memory (core memory $libc "memory"))
      (realloc (core func $libc "realloc"))))
)
