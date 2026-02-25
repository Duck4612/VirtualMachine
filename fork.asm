;fork.asm
;program to demonstrate/test fork functionality of virtual machine

SWI 1			;fork interrupt
BEQ CHILD		;branch to child label if return value of fork is 0
SWI 2			;wait interrupt
MVI R0 100		;set R0 to 100
SWI 30			;print R0 interrupt
SWI 0			;halt
CHILD MVI R0 20		;set child R0 to 20
SWI 30 			;print R0 interrupt
SWI 3			;exit child

