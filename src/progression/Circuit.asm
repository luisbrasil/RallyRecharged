; Local Circuit results for the supported 32-bit game. The host enters with
; EAX = human count, ESI = game state. Keep its stack frame and continue into
; the original mode dispatch, which handles cup completion and best records.
.386
.model flat
.code
entryPoint LABEL BYTE
transfer MACRO opcode, target
    db opcode
    dd target - 041A15Eh - ($ - entryPoint) - 4
ENDM

    xor ebp, ebp                  ; zero selects the original solo lookup
    cmp eax, 1
    je SHORT roster
    cmp eax, 2
    jb SHORT skipResult
    cmp eax, 4
    ja SHORT skipResult
    cmp dword ptr [esp+20h], 4   ; Circuit
    jne SHORT skipResult
    cmp byte ptr [esi+34B4h], 0  ; Network: Game
    jne SHORT skipResult

    ; Human slots precede CPU slots. Use the game's settled standings,
    ; including its own tie order. Require every racer exactly once.
    movzx ecx, word ptr [esi+212Eh]
    cmp ecx, eax
    jb SHORT skipResult
    cmp ecx, 8
    ja SHORT skipResult
    xor edx, edx
    xor ebx, ebx                  ; visited racer IDs
scanRank:
    cmp edx, ecx
    jae SHORT roster
    mov eax, [esi+edx*4+2EB0h]
    inc edx
    dec eax
    cmp eax, ecx
    jae SHORT skipResult
    bts ebx, eax
    jc SHORT skipResult
    cmp ax, [esi+212Ch]
    jae SHORT scanRank
    inc eax
    test ebp, ebp
    jnz SHORT scanRank
    mov ebp, eax
    jmp SHORT scanRank
roster:
    mov ecx, [esp+1Ch]
    transfer 0E8h, 041BF60h       ; race context
    mov edi, [eax+2Ch]
nextDriver:
    test edi, edi
    jz SHORT skipResult
    test ebp, ebp
    jz SHORT checkDriver
    cmp [edi+4Ch], ebp
    jne SHORT advance
checkDriver:
    mov eax, [edi]
    mov ecx, edi
    call dword ptr [eax+14h]     ; native player eligibility
    test al, al
    jnz SHORT selected
advance:
    mov edi, [edi+1Ch]
    jmp SHORT nextDriver
skipResult:
    transfer 0E9h, 041B64Eh       ; leave scoring untouched
selected:
    mov [esp+14h], edi           ; shared source of points, time and character
    mov ebp, [edi+4Ch]
    xor ebx, ebx
    mov [esp+34h], bl            ; no record changes yet
    push ebx
    push ebx
    push ebx
    push ebx
    push 0C8h                    ; difficulty
    mov ecx, esi
    transfer 0E8h, 0446240h
    mov [esp+18h], eax
    mov bl, 3
    lea ecx, [esi+2EB0h]
podium:
    cmp [ecx], ebp
    je SHORT done
    add ecx, 4
    dec ebx
    jnz SHORT podium
done:
END
