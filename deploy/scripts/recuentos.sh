#!/usr/bin/env bash
# Filas de cada tabla:  ./scripts/recuentos.sh [base]
source "$(dirname "$0")/comun.sh"
recuentos "${1:-farmacovigilancia}"
