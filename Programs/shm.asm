SHM .STRING areallylongtestkey

SEM .STRING b


ADR R0 SHM
MVI R1 4
SWI 16		;request a shared memory location with a space of 4
MOV R4 R0
SWI 30
SWI 34

SWI 17
SWI 18
SWI 19

SWI 0
