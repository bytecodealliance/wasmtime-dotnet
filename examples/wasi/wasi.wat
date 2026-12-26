;; Stands in for a compiled program. It greets its first
;; argument, or exits with code 2 if there is none.
(module
  (import "wasi_snapshot_preview1" "args_sizes_get"
    (func $args_sizes_get (param i32 i32) (result i32)))
  (import "wasi_snapshot_preview1" "args_get"
    (func $args_get (param i32 i32) (result i32)))
  (import "wasi_snapshot_preview1" "fd_write"
    (func $fd_write (param i32 i32 i32 i32) (result i32)))
  (import "wasi_snapshot_preview1" "proc_exit"
    (func $proc_exit (param i32)))

  (memory (export "memory") 1)
  (data (i32.const 32) "Hello, ")
  (data (i32.const 40) "Usage: greet <name>\n")

  (func (export "_start")
    ;; Store the number of arguments at 0 and their size at 4.
    (drop (call $args_sizes_get (i32.const 0) (i32.const 4)))
    (if (i32.lt_u (i32.load (i32.const 0)) (i32.const 2))
      (then
        (call $print (i32.const 40) (i32.const 20))
        (call $proc_exit (i32.const 2))))

    ;; Store the arguments at 256 and their addresses at 64.
    (drop (call $args_get (i32.const 64) (i32.const 256)))
    (call $print (i32.const 32) (i32.const 7))

    ;; The name is the last argument. It ends with a zero
    ;; byte, which is replaced with a line break.
    (i32.store8
      (i32.add (i32.const 255) (i32.load (i32.const 4)))
      (i32.const 10))
    (call $print
      (i32.load (i32.const 68))
      (i32.sub
        (i32.add (i32.const 256) (i32.load (i32.const 4)))
        (i32.load (i32.const 68)))))

  ;; Writes a string to standard output.
  (func $print (param $address i32) (param $length i32)
    (i32.store (i32.const 8) (local.get $address))
    (i32.store (i32.const 12) (local.get $length))
    (drop (call $fd_write
      (i32.const 1) (i32.const 8) (i32.const 1) (i32.const 16))))
)
