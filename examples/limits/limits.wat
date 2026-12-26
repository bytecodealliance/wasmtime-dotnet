(module
  (memory 1)

  ;; Adds pages to the memory. Returns the size
  ;; before that, or -1 if it could not grow.
  (func (export "grow") (param i32) (result i32)
    local.get 0
    memory.grow)

  ;; Never returns.
  (func (export "spin")
    (loop
      br 0))
)
