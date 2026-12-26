(module
  ;; The greatest common divisor of two numbers.
  (func (export "gcd") (param $a i32) (param $b i32) (result i32)
    (local $rest i32)
    (loop $next
      (if (local.get $b)
        (then
          (local.set $rest
            (i32.rem_u (local.get $a) (local.get $b)))
          (local.set $a (local.get $b))
          (local.set $b (local.get $rest))
          (br $next))))
    local.get $a)
)
