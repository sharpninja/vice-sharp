# ViceSharp task groups and PR delivery

This delivery proposal organizes all 23 tasks from the [acceptance audit draft](../receipts/ac-audit/20261212T070901/task-group/report.v2.md) under `PLAN-VICEORACLE-001`. The draft remains the source for numbered tasks, dependencies and the crosswalk for 2,237 acceptance criteria and two records without criteria. The [Phase E plan](PLAN-PHASEE-001.yaml) remains the source for Phase E scope and acceptance gates.

## Proposed task groups

Each line assigns the original audit task numbers to one group. Internal task dependencies remain in the group. Cross-group dependencies apply to the tasks that consume the named result.

- **Evidence baseline** (1, 2, 3, 20, 21). Pin the candidate and evidence inputs, reconcile previously accepted criteria and zero-criterion records, and record evidence-admissibility decisions. Publish the source pin from Task 3 and the adjudications from Task 2 individually so downstream work can proceed when its actual inputs are ready. Own the shared audit crosswalk and plan indexes.
- **CPU and REU** (4, 5, 6, 7, 8). Use the pinned inputs from Tasks 2 and 3. Own CPU and processor-port code, REU arbitration and CPU contract tests. Keep the opcode families together for production edits because they share the same execution engine and decode paths. Assign separate source-analysis and mock-test work by opcode family.
- **CIA** (9). Use the pinned inputs from Tasks 2 and 3. Own CIA chip behavior and its tests. Hand C64 bus scheduling and snapshot integration changes to the designated integration owner.
- **VIC-II** (10). Use the pinned inputs from Tasks 2 and 3. Own VIC-II implementation, arbitration and raster behavior, and chip-owned tests. Coordinate any C64 bus changes with the integration owner.
- **Native oracle and observer** (11). Use the source pin from Task 3. Own observer, comparison and observer-owned trace tests. Publish observer and trace contract revisions for consumers. Lockstep execution still requires the complete MOS6510 prerequisite.
- **VSF restore** (12, 13). Use the pinned inputs from Tasks 2 and 3. Own the restore transaction, snapshot mapping and media continuation tests. Keep both tasks in one group because they share the restore contract. Preserve the approved VSF gate order and consume accepted device and oracle artifacts at integration.
- **Remaining evidence** (14, 15). Task 14 consumes Tasks 2 and 3. Task 15 consumes Task 3. Own criterion-specific evidence and determinism analysis. Send any production correction to the group that owns the affected file and record the dependency on its resulting PR before closing the affected criterion.
- **Future-phase handoff** (16, 17, 18, 19). Record the dispositions for the existing future obligations in a documentation PR. Implementation stays under the approved gates for those phases. This group does not gate the Phase E integration group.
- **Phase E integration** (22). Consume the exact accepted artifacts and PR revisions from Tasks 1 through 15, 20 and 21. Own shared C64 machine and host wiring, project files, package pins, and generated manifests where other groups need changes. Run the approved Phase E checks on the combined candidate.
- **Audit closure** (23). Depend on all 22 preceding tasks and review the complete audit disposition set. The final verdict is separate from the Phase E verdict and from the acceptance gates of future work.

## Dispatch and PRs

1. Start eligible read-only evidence collection, design and mock work in parallel. Check the actual artifact dependency before starting production work, and observe the native group design and mock evidence checks when those groups are available. A candidate pin is a shared input, not a reason to wait for unrelated evidence from the baseline group.
2. Give each dispatched group its own branch, repository-local worktree and test output directory. Record the group owner, the base SHA, the expected files and the output location before dispatch. Keep one active assignment and one started task per QBrain group. Run at most one Nuke invocation in each worktree.
3. Open one PR per independently mergeable group against the approved integration branch. Use `develop` for the ViceSharp landing PRs. If product acceptance requires a combined candidate, use the active Phase E branch as the intermediate PR base and land the promotion PR in `develop` after the Phase E gates. Preserve the existing in-flight Phase E candidate and defer overlapping product edits until its files are released.
4. Assign each shared file to one PR. The integration owner handles any shared changes to `C64BusPolicy.cs`, solution and project files, package pins and generated manifests. A dependent PR names the producer PR and the expected revision or digest. Merge the producer first, update the consumer to the resulting base, and rerun the affected group checks. Unrelated PRs can merge in either order.
5. Each PR names its task numbers and criteria, includes applicable mock and real test evidence, and identifies any prerequisite PR. Apply the existing group and phase validation gates. Preserve the final independent task required for native group completion, with dependencies on that group's other tasks.
6. After confirming a PR merged and its commits or equivalent patches landed, preserve required evidence and any local changes, then remove the linked worktree and retire the source branch locally and on GitHub. For a closed PR without a merge, preserve its unique changes and record the disposition before removing its checkout or branch.

## QBrain publication

The Codex plugin verified umbrella TODO `PLAN-VICEORACLE-001` in request `req-20261216T100047Z-b544`. The native workflow query returned `method_not_found` in `req-20261216T100051Z-be13`. The typed client returned `Unknown client: TaskGroups` in `req-20261216T100054Z-8d97`. The tool registry returned zero Task Group results in `req-20261216T100057Z-9c68`. The proposed groups have no native identifiers. Apply these assignments and dependencies through the supported native interface when it is available.
