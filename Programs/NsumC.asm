EMPT .STRING Empty	;sephamore/mutex keys
FULL .STRING Full
MUT1 .STRING Mutex1
MUT2 .STRING Mutex2
MUT3 .STRING Mutex3
MUT4 .STRING Mutex4
MUT5 .STRING Mutex5
MUT6 .STRING Mutex6

SHM1 .STRING Shm1	;shared memory keys
SHM2 .STRING Shm2
SHM3 .STRING Shm3
SHM4 .STRING Shm4
SHM5 .STRING Shm5
SHM6 .STRING Shm6


VA1 .WORD		;store the addresses of shared memory locations
VA2 .WORD
VA3 .WORD
VA4 .WORD
VA5 .WORD
VA6 .WORD

ADR R0 MUT1 
SWI 14
SWI 15

ADR R2 VA1		;for each shared memory region to allocate, put the virtual address of SHM[n] in VA[n]
ADR R0 SHM1
SWI 17
STR R0 R2

ADR R2 VA2
ADR R0 SHM2
SWI 17
STR R0 R2

ADR R2 VA3
ADR R0 SHM3
SWI 17
STR R0 R2

ADR R2 VA4
ADR R0 SHM4
SWI 17
STR R0 R2

ADR R2 VA5
ADR R0 SHM5
SWI 17
STR R0 R2

ADR R2 VA6
ADR R0 SHM6
SWI 17
STR R0 R2

MVI R1 1		;R1 functions as incrementer
MVI R3 5		;6 * R3 times to consume before finishing
MutexLoop
   ;consume 1

	ADR R0 FULL	;wait empty
	SWI 11
	ADR R0 MUT1	;wait Mutex1
	SWI 14

	ADR R0 VA1
	LDR R2 R0
	LDR R2 R2
	SWI 32

	ADR R0 MUT1 	;unlock mutexn
	SWI 15
	ADR R0 EMPT 	;signal full
	SWI 12
	
   ;consume 2
	ADR R0 FULL	;wait empty
	SWI 11
	ADR R0 MUT2	;wait Mutex1
	SWI 14

	ADR R0 VA2
	LDR R2 R0
	LDR R2 R2
	SWI 32

	ADR R0 MUT2 	;unlock mutexn
	SWI 15
	ADR R0 EMPT 	;signal full
	SWI 12

   ;consume 3
	ADR R0 FULL	;wait empty
	SWI 11
	ADR R0 MUT3	;wait Mutex1
	SWI 14

	ADR R0 VA3
	LDR R2 R0
	LDR R2 R2
	SWI 32

	ADR R0 MUT3 	;unlock mutexn
	SWI 15
	ADR R0 EMPT 	;signal full
	SWI 12
	
   ;consume 4
	ADR R0 FULL	;wait empty
	SWI 11
	ADR R0 MUT4	;wait Mutex1
	SWI 14

	ADR R0 VA4
	LDR R2 R0
	LDR R2 R2
	SWI 32

	ADR R0 MUT4 	;unlock mutexn
	SWI 15
	ADR R0 EMPT 	;signal full
	SWI 12

   ;consume 5
	ADR R0 FULL	;wait empty
	SWI 11
	ADR R0 MUT5	;wait Mutex1
	SWI 14

	ADR R0 VA5
	LDR R2 R0
	LDR R2 R2
	SWI 32

	ADR R0 MUT5 	;unlock mutexn
	SWI 15
	ADR R0 EMPT 	;signal full
	SWI 12
	
   ;consume 6
	ADR R0 FULL	;wait empty
	SWI 11
	ADR R0 MUT6	;wait Mutex1
	SWI 14

	ADR R0 VA6
	LDR R2 R0
	LDR R2 R2
	SWI 32

	ADR R0 MUT6 	;unlock mutexn
	SWI 15
	ADR R0 EMPT 	;signal full
	SWI 12
   
   ;while true
	CMP R3 R1
	SUB R3 R3 R1
	BNE MutexLoop	

	SWI 0

	
