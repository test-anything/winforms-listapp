#!/bin/sh
# Convert *_fmb.xml -> .fmb -> .fmx (Linux). Edit FORMS_BIN and DB first.
FORMS_BIN=${FORMS_BIN:-$DOMAIN_HOME/config/fmwconfig/components/FORMS/instances/forms1/bin}
DB=${DB:-clinic/clinic@CLINICDB}
export TERM=vt220
for M in CLINIC_MAIN PATIENTS DOCTORS APPOINTMENTS; do
  echo "===== $M ====="
  "$FORMS_BIN/frmxml2f.sh" OVERWRITE=YES "${M}_fmb.xml" || exit 1
  "$FORMS_BIN/frmcmp_batch.sh" module="$M.fmb" userid="$DB" module_type=form compile_all=yes || exit 1
done
