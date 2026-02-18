; adr.asm
; Program to get the address of a labeled data value
; Result: R2 = address of VAL

VAL .WORD 42

ADR R2 VAL		;Get the address of VAL and store it in R2
SWI 0			;Halt

