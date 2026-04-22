;produces the sum from 1 to i, for i=1 to i=n

MUTEX .STRING Mutex

InKey .STRING In
OutKey .STRING Out
BufferKey .STRING Buffer

InAdr .WORD
OutAdr .WORD
BufferAdr .WORD

Buffersize .WORD 24

I .WORD 1		;storage to compensate for low register count
N .WORD 31		;produce while i < N
Link .WORD 
LastProduced .WORD

ADR R0 MUTEX		;get mutex key
SWI 11 			;initialize mutex
SWI 12			;lock mutex while finishing initialization

MVI R1 4		;in and out are 4 bytes (for an int)
ADR R2 InAdr		;get address to store In shared memory region address
ADR R0 InKey		;get In key
SWI 20			;create In shm 
STR R0 R2		;store In address at InAdr

ADR R2 OutAdr		;same as above except for out
ADR R0 OutKey
SWI 20
STR R0 R2

ADR R1 Buffersize	;get buffer size
LDR R1 R1		

ADR R2 BufferAdr	;same as above except for Buffer
ADR R0 BufferKey
SWI 20
STR R0 R2

ADR R0 MUTEX		;get mutex key
SWI 13			;unlock mutex 

MutexLoop
	BL ProduceLoop		;go to produce
	MVI R1 4		;R1 = size of int in bytes
	InEqualOut
	
		ADR R2 InAdr	;R2 = In
		LDR R2 R2		;load address of In address
		LDR R2 R2		;load address of In

		ADR R3 OutAdr	;R3 = Out
		LDR R3 R3
		LDR R3 R3

				;R4 = Buffersize
		ADR R4 Buffersize	
		LDR R4 R4

		ADD R5 R2 R1	;R5 = In + 4

	Mod	CMP R5 R4	;mod function is finished if R5 - R4 <= 0 (In+4 - Buffersize <= 0)
		BLT ModDone
		BEQ ModDone
		SUB R5 R5 R4	;R5 = In + 4 - Buffersize
		B Mod		


	ModDone	
		CMP R5 R3	;while ((In + 4) % Buffersize) != Out), branch
		BEQ InEqualOut	

	;R2 = in (and later the address to store in + 1)
	;R3 = the produced value
	;R4 = the address of where to store
	;R5 = in + 1 (really in + 4 because an int is 4 bytes)

	ADR R0 MUTEX		;get mutex key
	SWI 12			;lock mutex

	ADR R3 LastProduced	;R3 = last produced value
	LDR R3 R3

	ADR R4 BufferAdr	;R4 = Buffer base address + In
	LDR R4 R4		
	ADD R4 R4 R2

	STR R3 R4		;store last produced value (R3) at Buffer base addres + In (R4)

	ADR R2 InAdr		;R2 = In address
	LDR R2 R2
	STR R5 R2		;store In + 1 mod buffersize (R5) at In address (R2)

	SWI 13			;unlock mutex

	B MutexLoop		;

ProduceLoop
;R1 = 1 (incrementing)
;R2 = produced value
;R3 = current value in summing from 1 to i (and otherwise is used for label addressing)
;R4 = i
;R5 = n

	ADR R3 Link		;store branch link (R5) at Link address (R3)
	STR R5 R3

	ADR R4 I		;R4 = I
	LDR R4 R4

	ADR R5 N		;R5 = N
	LDR R5 R5

	MVI R1 1		;R1 = increment value
	MVI R2 0		;R2 = total running sum
	MVI R3 1		;R3 = current summand (between 1 and i)

	ProduceInnerLoop
		ADD R2 R2 R3	;R2 += R3
		CMP R4 R3	;summing is finished if R3 = I
		ADD R3 R3 R1	;R3 += 1
		BNE ProduceInnerLoop

	ADR R3 LastProduced	;store last produced (R2) at LastProduced address (R3)
	STR R2 R3

	CMP R4 R5		;while (I < N), branch
	BNE MutexLink

	;clean up shared memory
	
	ADR R0 InKey
	SWI 23
	ADR R0 OutKey
	SWI 23
	ADR R0 BufferKey
	SWI 23
	ADR R0 MUTEX
	SWI 14
	SWI 0

MutexLink
	ADD R4 R4 R1		; I += 1
	ADR R3 I
	STR R4 R3
	
	ADR R3 Link		;R5 = Link value
	LDR R5 R3
	BX R5

	
